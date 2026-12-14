using System.Text.Json.Nodes;

namespace Acceptance.Tests;

// Cases that need loans past their due date stay in each backend's own tests, where time can move
public class VisitorFlowTest : FlowTest
{
    private static object Role(string name)
    {
        return new { name, requiresGrade = false, maxDays = 7, maxActiveLoans = 5, overdueBlockThreshold = 1, graceDays = 0 };
    }

    private string Visitors(string path = "")
    {
        return $"/api/institutions/{InstitutionId}/visitors{path}";
    }

    private async Task<long> Role(long institution)
    {
        return (await Admin.Post($"/api/institutions/{institution}/visitor-roles", Role("Reader")).Expect(Created)).Id();
    }

    private async Task<long> Visitor(long role, string name = "Ana")
    {
        return (await Staff.Post(Visitors(), new { name, roleId = role }).Expect(Created)).Id();
    }

    // A copy of a new book, with no label
    private async Task<long> Copy(long library)
    {
        long book = (await Admin.Post("/api/books", new { title = "Book" }).Expect(Created)).Id();
        JsonNode entry = await Admin
            .Post($"/api/libraries/{library}/stock-entries", new { reason = "PURCHASE", items = new[] { new { bookId = book, quantity = 1 } } })
            .Expect(Created);
        return entry["copies"]![0]!["copyId"].Long();
    }

    private async Task<long[]> Copies(long library, int count)
    {
        List<long> copies = [];
        for (int i = 0; i < count; i++)
        {
            copies.Add(await Copy(library));
        }
        return [.. copies];
    }

    private Task<HttpResponseMessage> Lend(long library, long visitor, long[] copies, ApiClient? who = null)
    {
        return (who ?? Staff).Post($"/api/libraries/{library}/loans", new { visitorId = visitor, copyIds = copies });
    }

    private Task<JsonNode> ResolveAll(JsonNode loan, string outcome)
    {
        object[] lines = [.. loan["lines"]!.AsArray().Select(line => new { lineId = line!.Id(), outcome })];
        return Librarian.Post($"/api/libraries/{loan["libraryId"].Long()}/loans/{loan.Id()}/resolutions", new { lines }).Expect(OK);
    }

    private async Task<string?> Reputation(long visitor)
    {
        return (await Staff.Get(Visitors($"/{visitor}")).Expect(OK))["reputation"].Text();
    }

    [Fact]
    public async Task Recovering_a_lost_copy_turns_the_loss_into_a_late_return()
    {
        long visitor = await Visitor(await Role(InstitutionId));
        long library = await Library(InstitutionId);
        long[] copies = await Copies(library, 3);
        await ResolveAll(await Lend(library, visitor, copies).Expect(Created), "LOST");
        (await Reputation(visitor)).ShouldBe("AT_RISK");

        await Staff.Post($"/api/libraries/{library}/stock-recoveries", new { copyIds = copies[..2] }).Expect(Created);

        (await Reputation(visitor)).ShouldBe("REGULAR");
    }

    [Fact]
    public async Task Incidents_weigh_on_the_reputation_and_serious_ones_can_put_it_at_risk()
    {
        long visitor = await Visitor(await Role(InstitutionId));
        long library = await Library(InstitutionId);
        await ResolveAll(await Lend(library, visitor, await Copies(library, 3)).Expect(Created), "RETURNED");
        (await Reputation(visitor)).ShouldBe("RELIABLE");

        string types = $"/api/institutions/{InstitutionId}/incident-types";
        await Staff.Post(types, new { name = "Noise", weight = 2, serious = false }).ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        long noise = (await Librarian.Post(types, new { name = "Noise", weight = 2, serious = false }).Expect(Created)).Id();
        long vandalism = (await Librarian.Post(types, new { name = "Vandalism", weight = 1, serious = true }).Expect(Created)).Id();

        string incidents = Visitors($"/{visitor}/incidents");
        await Staff.Post(incidents, new { typeId = noise }).Expect(Forbidden);
        await Librarian.Post(incidents, new { typeId = noise }).Expect(Created);
        (await Reputation(visitor)).ShouldBe("REGULAR");

        long last = 0;
        for (int i = 0; i < 3; i++)
        {
            last = (await Librarian.Post(incidents, new { typeId = vandalism }).Expect(Created)).Id();
        }
        (await Reputation(visitor)).ShouldBe("AT_RISK");
        (await Staff.Get(incidents).Expect(OK)).AsArray().Count.ShouldBe(4);

        await Staff.Delete($"{incidents}/{last}").Expect(Forbidden);
        await Librarian.Delete($"{incidents}/{last}").Expect(NoContent);
        (await Reputation(visitor)).ShouldBe("REGULAR");
    }

    [Fact]
    public async Task Institutions_start_with_the_templates_and_only_librarians_adjust_them()
    {
        await Librarian.Post("/api/templates/visitor-roles", Role("Reader")).ExpectError(Forbidden, "REQUIRES_ADMIN");
        await Admin.Post("/api/templates/visitor-roles", Role("Reader")).Expect(Created);
        // A new organization already has every grade as a template
        JsonNode grades = await Admin.Get("/api/templates/school-grades").Expect(OK);

        JsonNode school = await Admin.Post("/api/institutions", new { name = "New school", timeZone = "America/Lima" }).Expect(Created);
        (await Admin.Get($"/api/institutions/{school.Id()}/visitor-roles").Expect(OK))
            .AsArray().Values("name").ShouldBe(["Reader", "Student", "Teacher"], ignoreOrder: true);
        (await Admin.Get($"/api/institutions/{school.Id()}/school-grades").Expect(OK)).AsArray().Count.ShouldBe(grades.AsArray().Count);

        string ownRoles = $"/api/institutions/{InstitutionId}/visitor-roles";
        await Staff.Post(ownRoles, Role("Guest")).ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        await Librarian.Post(ownRoles, Role("Guest")).Expect(Created);
    }

    [Fact]
    public async Task Visitors_stay_inside_their_institution()
    {
        long role = await Role(InstitutionId);
        long visitor = await Visitor(role);
        long other = await Institution("Other school");

        await Staff.Get($"/api/institutions/{other}/visitors").Expect(NotFound);
        await Admin.Post($"/api/institutions/{other}/visitors", new { name = "Bea", roleId = role }).Expect(NotFound);

        long otherLibrary = await Library(other);
        await Lend(otherLibrary, visitor, [await Copy(otherLibrary)], Admin).Expect(NotFound);
    }

    [Fact]
    public async Task Open_loans_block_deactivation()
    {
        long visitor = await Visitor(await Role(InstitutionId));
        long library = await Library(InstitutionId);
        await Lend(library, visitor, [await Copy(library)]).Expect(Created);

        await Staff.Patch(Visitors($"/{visitor}/deactivate")).ExpectError(Conflict, "VISITOR_HAS_OPEN_LOANS");
    }

    [Fact]
    public async Task The_loan_limit_counts_the_copies_out_in_every_library()
    {
        long visitor = await Visitor(await Role(InstitutionId));
        long main = await Library(InstitutionId);
        long annex = await Library(InstitutionId, "Annex");
        await Lend(main, visitor, await Copies(main, 3)).Expect(Created);

        JsonNode problem = await Lend(annex, visitor, await Copies(annex, 3)).ExpectError(Conflict, "LOAN_LIMIT_EXCEEDED");
        problem["openLoans"]![0]!["library"]!.Id().ShouldBe(main);
        problem["openLoans"]![0]!["open"].Long().ShouldBe(3);
        await Lend(annex, visitor, await Copies(annex, 2)).Expect(Created);
    }

    [Fact]
    public async Task Reputation_spans_the_libraries_and_tells_where_each_infraction_happened()
    {
        long role = await Role(InstitutionId);
        long ana = await Visitor(role);
        long bea = await Visitor(role, "Bea");
        long cris = await Visitor(role, "Cris");
        await Staff.Patch(Visitors($"/{cris}/deactivate")).Expect(OK);
        long main = await Library(InstitutionId);
        long annex = await Library(InstitutionId, "Annex");

        JsonNode loan = await ResolveAll(await Lend(main, ana, await Copies(main, 3)).Expect(Created), "RETURNED_DAMAGED");
        long noise = (await Librarian
            .Post($"/api/institutions/{InstitutionId}/incident-types", new { name = "Noise", weight = 2, serious = false })
            .Expect(Created)).Id();
        string incidents = Visitors($"/{ana}/incidents");
        await Librarian.Post(incidents, new { typeId = noise, libraryId = annex }).Expect(Created);
        // An incident on a loan stays in the loan's library, and only the institution's libraries count
        await Librarian.Post(incidents, new { typeId = noise, loanLineId = loan["lines"]![0]!.Id(), libraryId = annex }).Expect(BadRequest);
        long elsewhere = await Library(await Institution("Other school"));
        await Librarian.Post(incidents, new { typeId = noise, libraryId = elsewhere }).Expect(NotFound);
        await Lend(annex, ana, [await Copy(annex)]).Expect(Created);

        JsonNode detail = await Staff.Get(Visitors($"/{ana}")).Expect(OK);
        detail["reputation"].Text().ShouldBe("REGULAR");
        JsonArray breakdown = detail["reputationBreakdown"]!.AsArray();
        breakdown.Count.ShouldBe(2);
        breakdown[0]!["library"]!["name"].Text().ShouldBe("Annex");
        breakdown[0]!["incidentPoints"].Long().ShouldBe(2);
        breakdown[1]!["library"]!["name"].Text().ShouldBe("Main");
        breakdown[1]!["damaged"].Long().ShouldBe(3);
        JsonArray openLoans = detail["openLoans"]!.AsArray();
        openLoans.Count.ShouldBe(1);
        openLoans[0]!["library"]!.Id().ShouldBe(annex);
        openLoans[0]!["open"].Long().ShouldBe(1);
        (await Staff.Get(incidents).Expect(OK))[0]!["library"]!.Id().ShouldBe(annex);

        // Inactive visitors stay out unless asked for
        (await Staff.Get(Visitors("?reputation=NEW")).Expect(OK)).Ids().ShouldBe([bea]);
        (await Staff.Get(Visitors("?reputation=REGULAR&reputation=AT_RISK")).Expect(OK)).Ids().ShouldBe([ana]);
        (await Staff.Get(Visitors("?active=false")).Expect(OK)).Ids().ShouldBe([cris]);

        JsonNode summary = await Staff.Get(Visitors("/summary")).Expect(OK);
        summary["total"].Long().ShouldBe(2);
        summary["reputation"]!["NEW"].Long().ShouldBe(1);
        summary["reputation"]!["REGULAR"].Long().ShouldBe(1);
        summary["reputation"]!["AT_RISK"].Long().ShouldBe(0);
        summary["withIncidents"].Long().ShouldBe(1);
        summary["withOverdueLoans"].Long().ShouldBe(0);
    }

    [Fact]
    public async Task The_loan_listing_tells_who_lent_each_loan_and_its_copies()
    {
        long role = await Role(InstitutionId);
        long visitor = await Visitor(role);
        long library = await Library(InstitutionId);
        string loans = $"/api/libraries/{library}/loans";
        JsonNode closed = await ResolveAll(await Lend(library, visitor, [await Copy(library)]).Expect(Created), "RETURNED");
        JsonNode open = await Lend(library, visitor, await Copies(library, 2)).Expect(Created);
        long other = await Visitor(role, "Bárbara");
        await Lend(library, other, [await Copy(library)], Librarian).Expect(Created);

        JsonNode own = await Staff.Get($"{loans}?visitorId={visitor}").Expect(OK);
        own.Ids().ShouldBe([open.Id(), closed.Id()]);
        JsonNode latest = own.Content()[0]!;
        latest["loanedByRole"].Text().ShouldBe("STAFF");
        latest["daysLate"].Long().ShouldBe(0);
        latest["openLineCount"].Long().ShouldBe(2);
        latest["lines"]!.AsArray().Values("bookTitle").ShouldBe(["Book", "Book"]);
        own.Content()[1]!["status"].Text().ShouldBe("CLOSED");
        (await Staff.Get($"{loans}?visitorId={other}").Expect(OK)).Content()[0]!["loanedByRole"].Text().ShouldBe("LIBRARIAN");
        // Names are searched ignoring case and accents
        JsonArray byName = (await Staff.Get($"{loans}?visitorName=barbara").Expect(OK)).Content();
        byName.Count.ShouldBe(1);
        byName[0]!["visitorId"].Long().ShouldBe(other);
        (await Staff.Get(Visitors("?search=BARBARA")).Expect(OK)).Ids().ShouldBe([other]);

        // Several statuses add up
        (await Staff.Get($"{loans}?status=CLOSED").Expect(OK)).Ids().ShouldBe([closed.Id()]);
        (await Staff.Get($"{loans}?status=OPEN").Expect(OK)).Content().Count.ShouldBe(2);
        (await Staff.Get($"{loans}?status=OPEN&status=CLOSED").Expect(OK)).Content().Count.ShouldBe(3);

        JsonNode summary = await Staff.Get($"{loans}/summary").Expect(OK);
        summary["open"].Long().ShouldBe(2);
        summary["overdue"].Long().ShouldBe(0);
        summary["closed"].Long().ShouldBe(1);
    }

    [Fact]
    public async Task The_listing_counts_the_copies_ever_lent_in_the_asked_library()
    {
        long role = await Role(InstitutionId);
        long ana = await Visitor(role);
        await Visitor(role, "Bea");
        long main = await Library(InstitutionId);
        long annex = await Library(InstitutionId, "Annex");
        await ResolveAll(await Lend(main, ana, await Copies(main, 2)).Expect(Created), "RETURNED");
        await Lend(main, ana, [await Copy(main)]).Expect(Created);
        await Lend(annex, ana, [await Copy(annex)]).Expect(Created);

        // Returned or not, only the asked library's; without loans there, none
        JsonArray listed = (await Staff.Get(Visitors($"?loansLibraryId={main}")).Expect(OK)).Content();
        listed[0]!["name"].Text().ShouldBe("Ana");
        listed[0]!["loanedCopies"].Long().ShouldBe(3);
        listed[1]!["loanedCopies"].Long().ShouldBe(0);
        // Without a library, no count
        (await Staff.Get(Visitors()).Expect(OK)).Content()[0]!["loanedCopies"].ShouldBeNull();
    }
}
