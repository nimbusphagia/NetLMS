using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public class CatalogScopeFlowTest : FlowTest
{
    private long _otherInstitution;
    private ApiClient _otherLibrarian = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _otherInstitution = await Institution("Other school");
        _otherLibrarian = await Account("other-librarian", "LIBRARIAN", _otherInstitution);
    }

    private string Own(string path)
    {
        return $"/api/institutions/{InstitutionId}{path}";
    }

    private string Other(string path)
    {
        return $"/api/institutions/{_otherInstitution}{path}";
    }

    private static async Task<long> Create(ApiClient who, string url, object body)
    {
        return (await who.Post(url, body).Expect(Created)).Id();
    }

    // Copies get the label their book derives, so they can be stuck on
    private async Task<long[]> Entry(long library, long book, int quantity = 1)
    {
        JsonNode entry = await Staff
            .Post($"/api/libraries/{library}/stock-entries", new { reason = "PURCHASE", items = new[] { new { bookId = book, quantity, labelParts = new { } } } })
            .Expect(Created);
        return [.. entry["copies"]!.AsArray().Select(copy => copy!["copyId"].Long())];
    }

    [Fact]
    public async Task Exclusive_catalog_is_written_by_staff_and_hidden_from_other_institutions()
    {
        await Create(Admin, "/api/authors", new { firstName = "Gabriel", lastName = "García" });
        await Librarian.Post("/api/authors", new { firstName = "Isabel" }).ExpectError(Forbidden, "REQUIRES_ADMIN");

        JsonNode allende = await Staff.Post(Own("/authors"), new { firstName = "Isabel", lastName = "Allende" }).Expect(Created);
        allende["institutionId"].Long().ShouldBe(InstitutionId);
        // An exclusive row may not repeat a shared one
        await Staff.Post(Own("/authors"), new { firstName = "GABRIEL", lastName = "garcía" }).Expect(Conflict);

        (await Staff.Get("/api/authors").Expect(OK)).Content().Count.ShouldBe(1);
        (await Staff.Get(Own("/authors?scope=EXCLUSIVE")).Expect(OK)).Ids().ShouldBe([allende.Id()]);
        (await Staff.Get(Own("/authors")).Expect(OK)).Content().Count.ShouldBe(2);
        (await Staff.Get(Own("/authors?search=garcia")).Expect(OK)).Content().Count.ShouldBe(1);

        await _otherLibrarian.Get(Own("/authors")).Expect(NotFound);
        (await _otherLibrarian.Get(Other("/authors")).Expect(OK)).Content().Count.ShouldBe(1);

        object byAllende = new { title = "Paula", writerIds = new[] { allende.Id() } };
        long paula = await Create(Staff, Own("/books"), byAllende);
        await _otherLibrarian.Post(Other("/books"), byAllende).Expect(NotFound);
        await Admin.Post("/api/books", byAllende).Expect(NotFound);

        await Staff.Get(Own($"/books/{paula}")).Expect(OK);
        await _otherLibrarian.Get(Other($"/books/{paula}")).Expect(NotFound);
        await Staff.Get($"/api/books/{paula}").Expect(NotFound);
    }

    [Fact]
    public async Task Other_organizations_see_none_of_the_catalog()
    {
        long book = await Create(Admin, "/api/books", new { title = "Libro", isbn = "9780306406157" });
        ApiClient foreign = await RegisterOrganization("foreign");

        await foreign.Get($"/api/books/{book}").Expect(NotFound);
        (await foreign.Get("/api/books").Expect(OK)).Content().ShouldBeEmpty();
        await foreign.Post("/api/books", new { title = "Otro", isbn = "9780306406157" }).Expect(Created);
    }

    [Fact]
    public async Task Label_data_of_an_exclusive_book_locks_only_once_placed_and_only_where_derived()
    {
        long library = await Create(Admin, Own("/libraries"), new { name = "Main" });
        long category = await Create(Staff, Own("/categories"), new { name = "Cuentos", code = "CU" });
        long book = await Create(Staff, Own("/books"), new { title = "Cuentos", categoryId = category });
        long manual = await Create(Staff, Own("/books"), new { title = "Quijote", categoryId = category });
        long foreignBook = await Create(_otherLibrarian, Other("/books"), new { title = "Ajeno" });

        string entries = $"/api/libraries/{library}/stock-entries";
        await Staff
            .Post(entries, new { reason = "PURCHASE", items = new[] { new { bookId = foreignBook, quantity = 1, labelParts = new { } } } })
            .Expect(NotFound);
        long copy = (await Entry(library, book)).Single();
        JsonNode manualEntry = await Staff
            .Post(entries, new { reason = "PURCHASE", items = new[] { new { bookId = manual, quantity = 1 } } })
            .Expect(Created);
        await Librarian
            .Post($"/api/libraries/{library}/books/{manual}/label", new { parts = new Dictionary<string, string> { ["TITLE"] = "CER" } })
            .Expect(Created);

        // Nothing stuck yet, so nothing is locked
        await Staff.Put(Own($"/categories/{category}"), new { name = "Cuentos", code = "CX" }).Expect(OK);
        await PlaceLabel(library, copy);
        await PlaceLabel(library, manualEntry["copies"]![0]!["copyId"].Long());

        // Its title is MANUAL on the label, so it can change
        await Librarian.Put(Own($"/books/{manual}"), new { title = "Don Quijote", categoryId = category }).Expect(OK);

        object retitled = new { title = "Otro titulo", categoryId = category };
        await Librarian.Put(Own($"/books/{book}"), retitled).ExpectError(Conflict, "LABEL_DATA_LOCKED");
        await Staff.Put(Own($"/books/{book}"), new { title = "Cuentos", categoryId = category, description = "Nueva" }).Expect(OK);

        await Staff.Put(Own($"/categories/{category}"), new { name = "Cuentos", code = "CC" }).ExpectError(Conflict, "LABEL_DATA_LOCKED");
        await Staff.Put(Own($"/categories/{category}"), new { name = "Relatos", code = "CX" }).Expect(OK);

        await Admin.Put(Own($"/books/{book}"), retitled).Expect(OK);
    }

    [Fact]
    public async Task Institution_catalog_mixes_shared_and_own_and_filters_by_stock()
    {
        long main = await Create(Admin, Own("/libraries"), new { name = "Main" });
        long annex = await Create(Admin, Own("/libraries"), new { name = "Annex" });
        long shared = await Create(Admin, "/api/books", new { title = "Compartido" });
        long exclusive = await Create(Staff, Own("/books"), new { title = "Propio" });
        await Create(Admin, "/api/books", new { title = "Sin ejemplares" });
        await Entry(main, shared);
        await Entry(annex, exclusive);

        (await Staff.Get(Own("/books")).Expect(OK)).Content().Count.ShouldBe(3);
        (await Staff.Get(Own("/books?stocked=true")).Expect(OK)).Content().Count.ShouldBe(2);
        (await Staff.Get(Own($"/books?stocked=true&libraryId={main}")).Expect(OK)).Ids().ShouldBe([shared]);
        // A library alone only scopes the counts: books without copies there stay listed
        (await Staff.Get(Own($"/books?libraryId={main}")).Expect(OK)).Content().Count.ShouldBe(3);
        // Copies of another institution don't count
        (await _otherLibrarian.Get(Other("/books?stocked=true")).Expect(OK)).Content().ShouldBeEmpty();
        await Admin.Get("/api/books?stocked=true").Expect(BadRequest);
    }

    [Fact]
    public async Task Institution_catalog_counts_copies_and_their_condition()
    {
        long main = await Create(Admin, Own("/libraries"), new { name = "Main" });
        long annex = await Create(Admin, Own("/libraries"), new { name = "Annex" });
        long book = await Create(Admin, "/api/books", new { title = "Contado" });
        long[] copies = await Entry(main, book, 3);
        await Entry(annex, book);
        await Librarian.Post($"/api/libraries/{main}/copies/{copies[0]}/damage", new { reason = "Roto" }).Expect(OK);
        // A label stuck before its book was renamed
        await PlaceLabel(main, copies[1]);
        await Admin.Put($"/api/books/{book}", new { title = "Recontado" }).Expect(OK);

        JsonNode counted = (await Staff.Get(Own("/books")).Expect(OK)).Content()[0]!["copies"]!;
        counted["total"].Long().ShouldBe(4);
        counted["available"].Long().ShouldBe(3);
        counted["damaged"].Long().ShouldBe(1);
        counted["outdatedLabels"].Long().ShouldBe(1);
        JsonNode inAnnex = (await Staff.Get(Own($"/books?libraryId={annex}")).Expect(OK)).Content()[0]!["copies"]!;
        inAnnex["total"].Long().ShouldBe(1);
        inAnnex["damaged"].Long().ShouldBe(0);
        (await Admin.Get("/api/books").Expect(OK)).Content()[0]!["copies"].ShouldBeNull();

        // One book's stock in one library, for its page
        JsonNode stock = await Staff.Get($"/api/libraries/{main}/books/{book}/stock").Expect(OK);
        stock["total"].Long().ShouldBe(3);
        stock["available"].Long().ShouldBe(2);
        stock["damaged"].Long().ShouldBe(1);
        stock["outdatedLabels"].Long().ShouldBe(1);
        JsonNode annexStock = await Staff.Get($"/api/libraries/{annex}/books/{book}/stock").Expect(OK);
        annexStock["total"].Long().ShouldBe(1);
        annexStock["damaged"].Long().ShouldBe(0);

        // The stock counts the whole catalog, not the page
        long other = await Create(Admin, "/api/books", new { title = "Otro" });
        await Entry(annex, other, 2);
        JsonNode all = await Staff.Get(Own("/books/stock")).Expect(OK);
        all["books"].Long().ShouldBe(2);
        all["copies"]!["total"].Long().ShouldBe(6);
        all["copies"]!["damaged"].Long().ShouldBe(1);
        all["copies"]!["outdatedLabels"].Long().ShouldBe(1);
        JsonNode annexAll = await Staff.Get(Own($"/books/stock?libraryId={annex}")).Expect(OK);
        annexAll["books"].Long().ShouldBe(2);
        annexAll["copies"]!["total"].Long().ShouldBe(3);
        annexAll["copies"]!["damaged"].Long().ShouldBe(0);
        await Admin.Get("/api/books/stock").Expect(BadRequest);
    }
}
