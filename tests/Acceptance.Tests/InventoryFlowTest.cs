using System.Net;
using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public class InventoryFlowTest : FlowTest
{
    private long _library;
    private long? _visitor;
    private int _titles;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _library = await Library(InstitutionId);
    }

    private string Url(string path)
    {
        return $"/api/libraries/{_library}{path}";
    }

    private ApiClient As(string who)
    {
        return who == "staff" ? Staff : Librarian;
    }

    // Titles whose first three letters differ, so their derived labels don't collide
    private Task<long> Book()
    {
        int n = _titles++;
        return Book($"T{(char)('A' + (n / 26))}{(char)('A' + (n % 26))}");
    }

    private async Task<long> Book(string title)
    {
        return (await Admin.Post("/api/books", new { title }).Expect(Created)).Id();
    }

    private Task<HttpResponseMessage> Entry(long book)
    {
        return Staff.Post(Url("/stock-entries"), new { reason = "PURCHASE", items = new[] { new { bookId = book, quantity = 1, labelParts = new { } } } });
    }

    // Registers a copy with its derived label
    private async Task<long> Copy(long book)
    {
        return (await Entry(book).Expect(Created))["copies"]![0]!["copyId"].Long();
    }

    private async Task<long> Copy()
    {
        return await Copy(await Book());
    }

    private Task<JsonNode> CopyDetail(long copy)
    {
        return Staff.Get(Url($"/copies/{copy}")).Expect(OK);
    }

    private async Task<long> Visitor()
    {
        if (_visitor is null)
        {
            JsonNode role = await Admin
                .Post($"/api/institutions/{InstitutionId}/visitor-roles", new { name = "Reader", requiresGrade = false, maxDays = 7, maxActiveLoans = 5, overdueBlockThreshold = 1, graceDays = 0 })
                .Expect(Created);
            JsonNode visitor = await Staff.Post($"/api/institutions/{InstitutionId}/visitors", new { name = "Ana", roleId = role.Id() }).Expect(Created);
            _visitor = visitor.Id();
        }
        return _visitor.Value;
    }

    private async Task<HttpResponseMessage> Lend(long copy, ApiClient? who = null)
    {
        return await (who ?? Staff).Post(Url("/loans"), new { visitorId = await Visitor(), copyIds = new[] { copy } });
    }

    // Lends the copy and resolves its loan line with the outcome
    private async Task<HttpResponseMessage> Resolution(long copy, string outcome, ApiClient who)
    {
        JsonNode loan = await Lend(copy).Expect(Created);
        return await who.Post(Url($"/loans/{loan.Id()}/resolutions"), new { lines = new[] { new { lineId = loan["lines"]![0]!.Id(), outcome } } });
    }

    private Task Resolve(long copy, string outcome)
    {
        return Resolution(copy, outcome, Librarian).Expect(OK);
    }

    private Task<HttpResponseMessage> Exit(long copy, string reason, ApiClient? who = null)
    {
        return (who ?? Librarian).Post(Url("/stock-exits"), new { reason, copyIds = new[] { copy } });
    }

    private Task<HttpResponseMessage> Recover(long copy)
    {
        return Staff.Post(Url("/stock-recoveries"), new { copyIds = new[] { copy } });
    }

    private Task<HttpResponseMessage> Transfer(long copy, long destination, ApiClient who)
    {
        return who.Post(Url("/stock-transfers"), new { destinationLibraryId = destination, copyIds = new[] { copy } });
    }

    private Task<HttpResponseMessage> Condition(long copy, string action, ApiClient who)
    {
        return who.Post(Url($"/copies/{copy}/{action}"), new { reason = "Torn pages" });
    }

    // The copies of the only movement of that type and reason
    private async Task<long[]> MovementCopies(string type, string reason)
    {
        JsonNode movements = await Staff.Get(Url($"/stock-movements?type={type}&reason={reason}")).Expect(OK);
        JsonNode movement = await Staff.Get(Url($"/stock-movements/{movements.Content().Single()!.Id()}")).Expect(OK);
        return [.. movement["copies"]!.AsArray().Select(line => line!["copyId"].Long())];
    }

    // Permissions

    [Theory]
    [InlineData("staff", "damage", 403)]
    [InlineData("librarian", "damage", 200)]
    [InlineData("staff", "repair", 403)]
    [InlineData("librarian", "repair", 200)]
    [InlineData("staff", "exit", 403)]
    [InlineData("librarian", "exit", 201)]
    [InlineData("staff", "transfer", 403)]
    [InlineData("librarian", "transfer", 201)]
    [InlineData("staff", "LOST", 403)]
    [InlineData("librarian", "LOST", 200)]
    [InlineData("staff", "DISCARDED", 403)]
    [InlineData("librarian", "DISCARDED", 200)]
    [InlineData("staff", "RETURNED_DAMAGED", 200)]
    [InlineData("staff", "entry", 201)]
    [InlineData("staff", "recovery", 201)]
    public async Task Exits_and_damage_need_a_librarian_while_entries_do_not(string who, string action, int expected)
    {
        long copy = await Copy();
        Task<HttpResponseMessage> result = action switch
        {
            "damage" => Condition(copy, "damage", As(who)),
            "repair" => Repair(copy, As(who)),
            "exit" => Exit(copy, "DISCARD", As(who)),
            "transfer" => Transfer(copy, await Library(InstitutionId, "Annex"), As(who)),
            "entry" => As(who).Post(Url("/stock-entries"), new { reason = "DONATION", items = new[] { new { bookId = await Book(), quantity = 1 } } }),
            "recovery" => Recovery(copy, As(who)),
            _ => Resolution(copy, action, As(who)),
        };

        if (expected == 403)
        {
            await result.ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        }
        else
        {
            await result.Expect((HttpStatusCode)expected);
        }
    }

    private async Task<HttpResponseMessage> Repair(long copy, ApiClient who)
    {
        await Condition(copy, "damage", Librarian).Expect(OK);
        return await Condition(copy, "repair", who);
    }

    private async Task<HttpResponseMessage> Recovery(long copy, ApiClient who)
    {
        await Resolve(copy, "LOST");
        return await who.Post(Url("/stock-recoveries"), new { copyIds = new[] { copy } });
    }

    // Damage

    [Fact]
    public async Task Damage_is_recorded_and_repair_lets_staff_lend_the_copy_again()
    {
        long copy = await Copy();
        await Condition(copy, "damage", Librarian).Expect(OK);
        await Condition(copy, "damage", Librarian).Expect(Conflict);
        await Lend(copy).ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        long other = await Copy();
        await Condition(other, "damage", Librarian).Expect(OK);
        await Lend(other, Librarian).Expect(Created);

        await Condition(copy, "repair", Librarian).Expect(OK);

        (await CopyDetail(copy))["damagedAt"].ShouldBeNull();
        JsonNode events = await Staff.Get(Url($"/copies/{copy}/condition-events")).Expect(OK);
        events.AsArray().Values("type").ShouldBe(["REPAIRED", "DAMAGED"]);
        await Lend(copy).Expect(Created);
    }

    [Fact]
    public async Task A_copy_returned_damaged_is_marked_damaged()
    {
        long copy = await Copy();

        await Resolution(copy, "RETURNED_DAMAGED", Staff).Expect(OK);

        JsonNode detail = await CopyDetail(copy);
        detail["status"].Text().ShouldBe("AVAILABLE");
        detail["damagedAt"].ShouldNotBeNull();
        JsonNode events = await Staff.Get(Url($"/copies/{copy}/condition-events")).Expect(OK);
        events.AsArray().Values("type").ShouldBe(["DAMAGED"]);
    }

    // Exits

    [Theory]
    [InlineData("LOST", "LOSS", "LOST")]
    [InlineData("DISCARDED", "DAMAGE", "DISCARDED")]
    public async Task Lost_and_discarded_loans_leave_an_exit(string outcome, string reason, string copyStatus)
    {
        long copy = await Copy();

        await Resolve(copy, outcome);

        (await CopyDetail(copy))["status"].Text().ShouldBe(copyStatus);
        (await MovementCopies("EXIT", reason)).ShouldBe([copy]);
    }

    [Fact]
    public async Task Transfers_and_recoveries_have_their_own_operations()
    {
        await Exit(await Copy(), "TRANSFER").Expect(BadRequest);
        foreach (string reason in new[] { "TRANSFER", "RECOVERY" })
        {
            await Librarian
                .Post(Url("/stock-entries"), new { reason, items = new[] { new { bookId = await Book(), quantity = 1 } } })
                .Expect(BadRequest);
        }
    }

    // Recovery

    [Fact]
    public async Task A_recovered_copy_keeps_its_number_and_label()
    {
        long copy = await Copy();
        await PlaceLabel(_library, copy);
        string? text = (await CopyDetail(copy))["label"]!["placedText"].Text();
        await Resolve(copy, "LOST");

        await Recover(copy).Expect(Created);

        JsonNode detail = await CopyDetail(copy);
        detail["status"].Text().ShouldBe("AVAILABLE");
        detail["copyNumber"].Long().ShouldBe(1);
        detail["label"]!["placedText"].Text().ShouldBe(text);
        detail["label"]!["state"].Text().ShouldBe("LABELLED");
        (await MovementCopies("ENTRY", "RECOVERY")).ShouldBe([copy]);
    }

    [Fact]
    public async Task A_recovered_copy_whose_label_was_taken_gets_the_next_number_and_needs_a_new_label()
    {
        long book = await Book();
        long copy = await Copy(book);
        await PlaceLabel(_library, copy);
        await Resolve(copy, "LOST");
        long replacement = await Copy(book);
        (await CopyDetail(replacement))["copyNumber"].Long().ShouldBe(1);
        await PlaceLabel(_library, replacement);

        await Recover(copy).Expect(Created);

        JsonNode detail = await CopyDetail(copy);
        detail["copyNumber"].Long().ShouldBe(2);
        detail["label"]!["placedText"].ShouldBeNull();
        detail["label"]!["state"].Text().ShouldBe("UNLABELLED");
    }

    [Fact]
    public async Task A_recovered_copy_with_another_number_keeps_its_label_as_outdated()
    {
        long book = await Book();
        long copy = await Copy(book);
        await PlaceLabel(_library, copy);
        string? text = (await CopyDetail(copy))["label"]!["placedText"].Text();
        await Resolve(copy, "LOST");
        long replacement = await Copy(book);

        await Recover(copy).Expect(Created);

        JsonNode label = await Staff.Get(Url($"/copies/{copy}/label")).Expect(OK);
        label["state"].Text().ShouldBe("OUTDATED");
        label["placedText"].Text().ShouldBe(text);
        // The recovered copy still shows the replacement's label, until it is relabelled
        JsonNode problem = await Staff
            .Post(Url("/labels/mark-placed"), new { labels = new[] { new { copyId = replacement, text } } })
            .Expect(Conflict);
        problem["detail"].Text().ShouldBe("Another copy of this library already shows this label");
    }

    [Fact]
    public async Task A_book_keeps_its_code_while_its_copies_are_lost()
    {
        long copy = await Copy(await Book("Mismo"));
        await Resolve(copy, "LOST");

        await Entry(await Book("Mismo")).Expect(Conflict);
        await Recover(copy).Expect(Created);
    }

    [Fact]
    public async Task Only_lost_copies_are_recovered()
    {
        long discarded = await Copy();
        await Resolve(discarded, "DISCARDED");
        long lostThenDiscarded = await Copy();
        await Resolve(lostThenDiscarded, "LOST");
        await Exit(lostThenDiscarded, "DISCARD").Expect(Created);

        await Recover(await Copy()).Expect(BadRequest);
        await Recover(discarded).Expect(BadRequest);
        await Recover(lostThenDiscarded).Expect(BadRequest);
    }

    // Listing

    [Fact]
    public async Task The_copy_listing_shows_the_inventory_unless_asked_for_other_statuses()
    {
        long book = await Book();
        long available = await Copy(book);
        long onLoan = await Copy(book);
        long lost = await Copy(book);
        await Resolve(lost, "LOST");
        await Lend(onLoan).Expect(Created);

        (await Staff.Get(Url($"/copies?bookId={book}")).Expect(OK)).Ids().ShouldBe([available, onLoan]);
        (await Staff.Get(Url($"/copies?bookId={book}&status=ON_LOAN&status=LOST")).Expect(OK)).Ids().ShouldBe([onLoan, lost]);
    }

    // Transfer

    [Fact]
    public async Task A_transfer_moves_the_copy_to_another_library_of_the_institution()
    {
        long copy = await Copy();
        long annex = await Library(InstitutionId, "Annex");

        JsonNode transfer = await Transfer(copy, annex, Librarian).Expect(Created);

        JsonNode moved = transfer["copies"]![0]!;
        moved["fromCopyId"].Long().ShouldBe(copy);
        (await CopyDetail(copy))["status"].Text().ShouldBe("TRANSFERRED");
        JsonNode arrived = await Staff.Get($"/api/libraries/{annex}/copies/{moved["copyId"].Long()}").Expect(OK);
        arrived["status"].Text().ShouldBe("AVAILABLE");
        JsonNode exit = await Staff.Get(Url($"/stock-movements/{transfer["exitMovementId"].Long()}")).Expect(OK);
        exit["type"].Text().ShouldBe("EXIT");
        exit["copies"]![0]!["copyId"].Long().ShouldBe(copy);
        JsonNode entry = await Staff.Get($"/api/libraries/{annex}/stock-movements/{transfer["entryMovementId"].Long()}").Expect(OK);
        entry["type"].Text().ShouldBe("ENTRY");
        entry["reason"].Text().ShouldBe("TRANSFER");
        entry["copies"]![0]!["copyId"].Long().ShouldBe(moved["copyId"].Long());
    }

    [Fact]
    public async Task Transfers_stay_inside_the_institution()
    {
        long other = await Library(await Institution("Other school"));

        await Transfer(await Copy(), other, Librarian).Expect(NotFound);
        await Transfer(await Copy(), other, Admin).Expect(BadRequest);
        await Transfer(await Copy(), _library, Librarian).Expect(BadRequest);
    }

    [Fact]
    public async Task Loan_lines_show_the_label_on_the_copy_or_the_one_it_should_have()
    {
        long unlabelled = await Copy();
        string? expected = (await Staff.Get(Url($"/copies/{unlabelled}/label")).Expect(OK))["text"].Text();
        JsonNode discarded = await Resolution(unlabelled, "DISCARDED", Librarian).Expect(OK);
        discarded["lines"]![0]!["label"].Text().ShouldBe(expected);

        long book = await Book("Viejo titulo");
        long labelled = await Copy(book);
        await PlaceLabel(_library, labelled);
        string? placed = (await CopyDetail(labelled))["label"]!["placedText"].Text();
        await Admin.Put($"/api/books/{book}", new { title = "Nuevo titulo" }).Expect(OK);
        (await CopyDetail(labelled))["label"]!["state"].Text().ShouldBe("OUTDATED");
        JsonNode lost = await Resolution(labelled, "LOST", Librarian).Expect(OK);
        lost["lines"]![0]!["label"].Text().ShouldBe(placed);
    }

    [Fact]
    public async Task Movement_copies_show_their_label()
    {
        JsonNode entry = await Entry(await Book()).Expect(Created);

        JsonNode movement = await Staff.Get(Url($"/stock-movements/{entry["movementId"].Long()}")).Expect(OK);

        movement["copies"]![0]!["label"]!["state"].Text().ShouldBe("UNLABELLED");
        movement["copies"]![0]!["label"]!["text"].Text().ShouldBe(entry["copies"]![0]!["labelText"].Text());
    }
}
