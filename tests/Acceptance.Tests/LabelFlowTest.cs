using System.Text.Json.Nodes;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Acceptance.Tests;

public class LabelFlowTest : FlowTest
{
    private const string MinimalLayout = """
        {"lines":[{"separator":"-","parts":[
          {"part":"TITLE","required":true,"editable":true},
          {"part":"COPY_NUMBER","required":true,"editable":false}]}]}
        """;

    private static readonly object NoParts = new { };

    private long _library;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _library = await Library(InstitutionId);
    }

    private string Url(string path)
    {
        return $"/api/libraries/{_library}{path}";
    }

    private static Dictionary<string, string> Parts(string part, string value)
    {
        return new() { [part] = value };
    }

    private async Task<long> Template(string name)
    {
        JsonNode schemes = await Admin.Get("/api/label-schemes").Expect(OK);
        return schemes.AsArray().Single(scheme => scheme!["template"]!.GetValue<bool>() && scheme["name"].Text() == name)!.Id();
    }

    private Task<HttpResponseMessage> CreateScheme(string name, string layout)
    {
        return Admin.Post("/api/label-schemes", new { name, layout = JsonNode.Parse(layout) });
    }

    private async Task<long> Create(string url, object body)
    {
        return (await Admin.Post(url, body).Expect(Created)).Id();
    }

    private Task<long> Book(object body)
    {
        return Create("/api/books", body);
    }

    private Task<long> Category(string name, string code)
    {
        return Create("/api/categories", new { name, code });
    }

    // A copy registered without label parts
    private async Task<long> Copy(long book)
    {
        JsonNode entry = await Staff
            .Post(Url("/stock-entries"), new { reason = "PURCHASE", items = new[] { new { bookId = book, quantity = 1 } } })
            .Expect(Created);
        return entry["copies"]![0]!["copyId"].Long();
    }

    private Task<HttpResponseMessage> CreateLabel(long book, ApiClient who, object parts)
    {
        return who.Post(Url($"/books/{book}/label"), new { parts });
    }

    private Task<JsonNode> Pattern(long book)
    {
        return Staff.Get(Url($"/books/{book}/label")).Expect(OK);
    }

    private Task<JsonNode> CopyLabel(long copy)
    {
        return Staff.Get(Url($"/copies/{copy}/label")).Expect(OK);
    }

    // The library's copies in any of these label states, by book and number
    private Task<JsonNode> CopiesIn(params string[] states)
    {
        return Staff.Get(Url($"/copies?{string.Join('&', states.Select(state => $"labelState={state}"))}")).Expect(OK);
    }

    private Task<JsonNode> LabelSummary()
    {
        return Staff.Get(Url("/copies/label-summary")).Expect(OK);
    }

    private Task<HttpResponseMessage> MarkPlaced(long copy, string text)
    {
        return Staff.Post(Url("/labels/mark-placed"), new { labels = new[] { new { copyId = copy, text } } });
    }

    private Task<HttpResponseMessage> Refresh(long book, object? parts)
    {
        return Staff.Post(Url($"/books/{book}/label/refresh"), parts is null ? "" : new { parts });
    }

    private Task<JsonNode> Suggestion(long book)
    {
        return Staff.Get(Url($"/books/{book}/label-suggestion")).Expect(OK);
    }

    private static JsonNode SuggestedPart(JsonNode suggestion, string part)
    {
        return suggestion["parts"]!.AsArray().Single(p => p!["part"].Text() == part)!;
    }

    // Schemes

    [Fact]
    public async Task Libraries_start_on_spring_and_admins_assign_a_copied_scheme()
    {
        (await Staff.Get(Url("")).Expect(OK))["labelSchemeId"].Long().ShouldBe(await Template("Spring"));
        (await Admin.Get("/api/label-schemes").Expect(OK)).AsArray().Values("name").ShouldBe(["Native", "Spring"]);

        long native = await Template("Native");
        await Admin.Put($"/api/label-schemes/{native}", new { name = "X" }).Expect(BadRequest);
        await Admin.Put($"/api/label-schemes/{native}", new { name = "X", layout = JsonNode.Parse(MinimalLayout) }).Expect(Forbidden);

        long scheme = (await CreateScheme("Mine", MinimalLayout).Expect(Created)).Id();
        await Librarian.Put(Url("/label-scheme"), new { labelSchemeId = scheme }).Expect(Forbidden);
        (await Admin.Put(Url("/label-scheme"), new { labelSchemeId = scheme }).Expect(OK))["labelSchemeId"].Long().ShouldBe(scheme);

        await Admin.Delete($"/api/label-schemes/{scheme}").Expect(Conflict);
    }

    [Theory]
    [InlineData("""{"lines":[{"parts":[{"part":"TITLE","required":true,"editable":true}]}]}""")]
    [InlineData("""
        {"lines":[{"parts":[{"part":"TITLE","required":true,"editable":true},
          {"part":"COPY_NUMBER","required":true,"editable":true}]}]}
        """)]
    [InlineData("""
        {"lines":[{"parts":[{"part":"TITLE","required":false,"editable":true},
          {"part":"COPY_NUMBER","required":true,"editable":false}]}]}
        """)]
    [InlineData("""
        {"lines":[{"parts":[{"part":"TITLE","required":true,"editable":true}]},
          {"parts":[{"part":"TITLE","required":true,"editable":true},
          {"part":"COPY_NUMBER","required":true,"editable":false}]}]}
        """)]
    [InlineData("""
        {"lines":[{"parts":[{"part":"AUTHOR_MALAGA","required":true,"editable":false},
          {"part":"COPY_NUMBER","required":true,"editable":false}]}]}
        """)]
    public async Task A_layout_needs_a_fixed_copy_number_another_required_part_no_repeats_and_an_editable_malaga_code(string layout)
    {
        await CreateScheme("Bad", layout).Expect(BadRequest);
    }

    // Labels

    [Fact]
    public async Task Native_labels_are_fully_derived_and_need_every_part()
    {
        await Admin.Put(Url("/label-scheme"), new { labelSchemeId = await Template("Native") }).Expect(OK);
        long narrativa = await Category("Narrativa", "NAR");
        long aventura = await Create($"/api/categories/{narrativa}/subcategories", new { name = "Aventura", code = "AVE" });
        long cervantes = await Create("/api/authors", new { firstName = "Miguel", lastName = "Cervantes" });
        long quijote = await Book(new { title = "El Quijote", writerIds = new[] { cervantes }, categoryId = narrativa, subcategoryId = aventura });
        long withoutSubcategory = await Book(new { title = "Otro", writerIds = new[] { cervantes }, categoryId = narrativa });

        await CreateLabel(withoutSubcategory, Librarian, NoParts).Expect(BadRequest);
        long copy = await Copy(quijote);
        (await CopyLabel(copy))["state"].Text().ShouldBe("NO_PATTERN");
        await CreateLabel(quijote, Staff, Parts("TITLE", "XYZ")).Expect(BadRequest);
        JsonNode label = await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        label["code"].Text().ShouldBe("NAR-CER-AVE-QUI");
        label["parts"]!["TITLE"]!["origin"].Text().ShouldBe("DERIVED");
        JsonNode copyLabel = await CopyLabel(copy);
        copyLabel["state"].Text().ShouldBe("UNLABELLED");
        copyLabel["text"].Text().ShouldBe("NAR-CER-AVE-QUI-1");

        // Later copies follow the book's label and cannot depart from it
        (await CopyLabel(await Copy(quijote)))["text"].Text().ShouldBe("NAR-CER-AVE-QUI-2");
        await CreateLabel(quijote, Librarian, NoParts).Expect(Conflict);
        await Librarian
            .Post(Url("/stock-entries"), new { reason = "PURCHASE", items = new[] { new { bookId = quijote, quantity = 1, labelParts = Parts("AUTHOR_LETTERS", "CERV") } } })
            .Expect(BadRequest);
    }

    [Fact]
    public async Task A_colliding_label_offers_alternatives_and_only_librarians_write_their_own()
    {
        long first = await Book(new { title = "Yo, robot" });
        long second = await Book(new { title = "Yo robots" });
        (await CreateLabel(first, Staff, NoParts).Expect(Created))["code"].Text().ShouldBe("YOR");

        JsonNode suggestion = await Suggestion(second);
        suggestion["text"].Text().ShouldBe("YOR / c.1");
        suggestion["collides"]!.GetValue<bool>().ShouldBeTrue();
        SuggestedPart(suggestion, "TITLE")["alternatives"]![0].Text().ShouldBe("ROB");
        await CreateLabel(second, Staff, NoParts).Expect(Conflict);
        await CreateLabel(second, Staff, Parts("TITLE", "MIO")).ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        JsonNode label = await CreateLabel(second, Staff, Parts("TITLE", "rob")).Expect(Created);
        label["code"].Text().ShouldBe("ROB");
        label["parts"]!["TITLE"]!["origin"].Text().ShouldBe("DERIVED");
    }

    [Fact]
    public async Task A_label_still_stuck_on_a_copy_is_not_free_for_another_book()
    {
        long first = await Book(new { title = "Yo, robot" });
        long stuck = await Copy(first);
        await CreateLabel(first, Staff, NoParts).Expect(Created);
        await PlaceLabel(_library, stuck);
        await Librarian
            .Put(Url($"/books/{first}/label"), new { parts = Parts("TITLE", "ASI"), changeReason = "Shorter" })
            .Expect(OK);

        long second = await Book(new { title = "Yo robots" });
        await Copy(second);
        await CreateLabel(second, Staff, NoParts).Expect(Conflict);

        await PlaceLabel(_library, stuck);
        (await CreateLabel(second, Staff, NoParts).Expect(Created))["code"].Text().ShouldBe("YOR");
    }

    // Against the printed table: "chill" is the greatest entry not after "chilon", "chil" its longest prefix
    [Fact]
    public async Task Malaga_suggests_the_authors_codes_then_the_floor_and_prefix_entries()
    {
        long chilon = await Create("/api/authors", new { firstName = "Juan", lastName = "Chilón" });
        await CreateLabel(await Book(new { title = "Galatea", writerIds = new[] { chilon }, deweyNumber = "860" }), Librarian, Parts("AUTHOR_MALAGA", "Ch9"))
            .Expect(Created);
        await CreateLabel(await Book(new { title = "Novelas", writerIds = new[] { chilon }, deweyNumber = "863.3" }), Librarian, Parts("AUTHOR_MALAGA", "Ch54"))
            .Expect(Created);

        JsonNode suggestion = await Suggestion(await Book(new { title = "Quijote", writerIds = new[] { chilon }, deweyNumber = "863.3" }));

        SuggestedPart(suggestion, "AUTHOR_MALAGA")["malaga"]!.AsArray().Values("code").ShouldBe(["Ch54", "Ch9", "Ch54", "Ch5", "Ch53", "Ch5"]);
    }

    // Recomposition

    [Fact]
    public async Task A_pattern_change_outdates_only_placed_labels_and_undoing_it_settles_them()
    {
        long novela = await Category("Novela", "NOV");
        long quijote = await Book(new { title = "Quijote", categoryId = novela });
        long placed = await Copy(quijote);
        long unlabelled = await Copy(quijote);
        await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        await PlaceLabel(_library, placed);

        JsonNode impact = await Admin.Put(Url("/label-scheme?dryRun=true"), new { labelSchemeId = await Template("Native") }).Expect(OK);
        impact["unresolved"].Long().ShouldBe(1);
        (await Pattern(quijote))["schemeId"].Long().ShouldBe(await Template("Spring"));

        await Admin.Put($"/api/categories/{novela}", new { name = "Novela", code = "NAR" }).Expect(OK);

        (await Pattern(quijote))["code"].Text().ShouldBe("NAR / QUI");
        JsonNode outdated = await CopyLabel(placed);
        outdated["state"].Text().ShouldBe("OUTDATED");
        outdated["placedText"].Text().ShouldBe("NOV / QUI / c.1");
        outdated["text"].Text().ShouldBe("NAR / QUI / c.1");
        (await CopyLabel(unlabelled))["text"].Text().ShouldBe("NAR / QUI / c.2");
        (await CopiesIn("UNLABELLED", "OUTDATED")).Ids().ShouldBe([placed, unlabelled]);
        await Refresh(quijote, null).Expect(BadRequest);

        await Admin.Put($"/api/categories/{novela}", new { name = "Novela", code = "NOV" }).Expect(OK);
        (await CopyLabel(placed))["state"].Text().ShouldBe("LABELLED");
        // Printed before the change was undone
        await MarkPlaced(unlabelled, "NAR / QUI / c.2").Expect(Conflict);
    }

    [Fact]
    public async Task A_shelf_counts_its_copies_like_the_catalog_and_lists_them_in_label_order()
    {
        long novela = await Category("Novela", "NOV");
        long quijote = await Book(new { title = "Quijote", categoryId = novela });
        long lazarillo = await Book(new { title = "Lazarillo", categoryId = novela });
        long unpatterned = await Book(new { title = "Ábaco", categoryId = novela });
        long placed = await Copy(quijote);
        long second = await Copy(quijote);
        long damaged = await Copy(lazarillo);
        long last = await Copy(unpatterned);
        await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        await CreateLabel(lazarillo, Staff, NoParts).Expect(Created);
        await PlaceLabel(_library, placed);
        await Admin.Post(Url($"/copies/{damaged}/damage"), new { reason = "Torn" }).Expect(OK);
        await Admin.Put($"/api/categories/{novela}", new { name = "Novela", code = "NAR" }).Expect(OK);

        JsonNode shelf = (await Staff.Get(Url("/shelves")).Expect(OK))[0]!;
        shelf["copies"]!["total"].Long().ShouldBe(4);
        shelf["copies"]!["damaged"].Long().ShouldBe(1);
        shelf["copies"]!["outdatedLabels"].Long().ShouldBe(1);
        JsonNode detail = await Staff.Get(Url($"/shelves/{shelf.Id()}")).Expect(OK);
        detail["copies"]!["total"].Long().ShouldBe(4);
        detail["copies"]!["outdatedLabels"].Long().ShouldBe(1);

        string copies = Url($"/shelves/{shelf.Id()}/copies");
        JsonNode ordered = await Staff.Get(copies).Expect(OK);
        ordered.Ids().ShouldBe([damaged, placed, second, last]);
        ordered.Content()[1]!["label"]!["state"].Text().ShouldBe("OUTDATED");
        (await Staff.Get($"{copies}?q=abaco").Expect(OK)).Ids().ShouldBe([last]);
        (await Staff.Get($"{copies}?q=nov%20%2F%20qui").Expect(OK)).Ids().ShouldBe([placed]);
        (await Staff.Get($"{copies}?damaged=true").Expect(OK)).Ids().ShouldBe([damaged]);
    }

    [Fact]
    public async Task Copies_filter_by_the_state_their_labels_show()
    {
        long novela = await Category("Novela", "NOV");
        long quijote = await Book(new { title = "Quijote", isbn = "9780306406157", categoryId = novela });
        long unpatterned = await Book(new { title = "Ábaco", categoryId = novela });
        long placed = await Copy(quijote);
        long unlabelled = await Copy(quijote);
        long none = await Copy(unpatterned);
        await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        await PlaceLabel(_library, placed);

        JsonNode labelled = await CopiesIn("LABELLED");
        labelled.Ids().ShouldBe([placed]);
        labelled.Content()[0]!["isbn"].Text().ShouldBe("9780306406157");
        (await CopiesIn("NO_PATTERN")).Content()[0]!["isbn"].ShouldBeNull();
        (await CopiesIn("UNLABELLED")).Ids().ShouldBe([unlabelled]);
        (await CopiesIn("NO_PATTERN")).Ids().ShouldBe([none]);
        (await CopiesIn("OUTDATED")).Content().ShouldBeEmpty();
        JsonNode summary = await LabelSummary();
        summary["noPattern"].Long().ShouldBe(1);
        summary["unlabelled"].Long().ShouldBe(1);
        summary["labelled"].Long().ShouldBe(1);
        summary["outdated"].Long().ShouldBe(0);

        await Admin.Put($"/api/categories/{novela}", new { name = "Novela", code = "NAR" }).Expect(OK);

        (await CopiesIn("LABELLED")).Content().ShouldBeEmpty();
        JsonNode outdated = await CopiesIn("OUTDATED");
        outdated.Ids().ShouldBe([placed]);
        outdated.Content()[0]!["label"]!["state"].Text().ShouldBe("OUTDATED");
        summary = await LabelSummary();
        summary["labelled"].Long().ShouldBe(0);
        summary["outdated"].Long().ShouldBe(1);
        JsonNode pending = await CopiesIn("UNLABELLED", "NO_PATTERN");
        pending["page"]!["totalElements"].Long().ShouldBe(2);
        pending.Ids().ShouldBe([unlabelled, none]);

        // Searched by title or stuck label, along with the state
        (await Staff.Get(Url("/copies?q=abaco")).Expect(OK)).Ids().ShouldBe([none]);
        (await Staff.Get(Url("/copies?q=nov%20%2F%20qui")).Expect(OK)).Ids().ShouldBe([placed]);
        (await Staff.Get(Url("/copies?q=quijote&labelState=UNLABELLED")).Expect(OK)).Ids().ShouldBe([unlabelled]);
    }

    [Fact]
    public async Task A_pattern_that_would_collide_waits_outdated_for_an_alternative()
    {
        long quijote = await Book(new { title = "Quijote" });
        long other = await Book(new { title = "Hamlet" });
        await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        long copy = await Copy(other);
        await CreateLabel(other, Staff, NoParts).Expect(Created);

        // Its new title would give it the code of the Quijote, so nothing changes yet
        await Admin.Put($"/api/books/{other}", new { title = "Quijote 2" }).Expect(OK);
        (await Pattern(other))["outdated"]!.GetValue<bool>().ShouldBeTrue();
        (await CopyLabel(copy))["text"].Text().ShouldBe("HAM / c.1");
        // Listed by the pattern it keeps, though it cannot be marked placed until a refresh
        (await CopiesIn("UNLABELLED")).Ids().ShouldBe([copy]);
        await MarkPlaced(copy, "HAM / c.1").Expect(BadRequest);

        JsonNode collision = await Refresh(other, null).Expect(Conflict);
        collision["alternatives"]!["TITLE"]![0].Text().ShouldBe("2");
        (await Refresh(other, Parts("TITLE", "2")).Expect(OK))["outdated"]!.GetValue<bool>().ShouldBeFalse();
        (await CopyLabel(copy))["text"].Text().ShouldBe("2 / c.1");
    }

    // Sheet

    [Fact]
    public async Task A_sheet_prints_one_layout_line_per_row_in_the_order_asked()
    {
        long novela = await Category("Novela", "NOV");
        long quijote = await Book(new { title = "Quijote", categoryId = novela });
        long first = await Copy(quijote);
        long second = await Copy(quijote);
        await CreateLabel(quijote, Staff, NoParts).Expect(Created);
        // Outside Latin-1
        long polish = await Category("Polaca", "ŁOD");
        long lalka = await Book(new { title = "Lalka", categoryId = polish });
        long polishCopy = await Copy(lalka);
        await CreateLabel(lalka, Staff, NoParts).Expect(Created);

        using HttpResponseMessage response = await Sheet(second, first, polishCopy);

        response.StatusCode.ShouldBe(OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        using PdfDocument pdf = PdfDocument.Open(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        string text = string.Join('\n', pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
        ShouldContainInOrder(text, $"#{second}", "NOV", "QUI", "c.2", $"#{first}", "c.1", $"#{polishCopy}");
        // Spring's standard font has no Ł and prints ?; .NET embeds one that has it
        text.ShouldMatch(@"[Ł?]OD[\s\S]*LAL");
        text.ShouldNotContain(" / ");

        long unlabelled = await Copy(await Book(new { title = "Hamlet" }));
        await Sheet(first, unlabelled).Expect(BadRequest);
        await Sheet(first, first).Expect(BadRequest);
    }

    private Task<HttpResponseMessage> Sheet(params long[] copyIds)
    {
        return Staff.Post(Url("/labels/sheet"), new { copyIds });
    }

    private static void ShouldContainInOrder(string text, params string[] parts)
    {
        int from = 0;
        foreach (string part in parts)
        {
            int at = text.IndexOf(part, from, StringComparison.Ordinal);
            at.ShouldBeGreaterThanOrEqualTo(0, $"'{part}' after position {from} in:\n{text}");
            from = at + part.Length;
        }
    }
}
