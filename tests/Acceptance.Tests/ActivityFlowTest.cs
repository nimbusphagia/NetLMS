using System.Text.Json.Nodes;

namespace Acceptance.Tests;

// Activity on past days needs backdated rows, so it stays in each backend's own tests
public class ActivityFlowTest : FlowTest
{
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

    private async Task<long> Book()
    {
        return (await Admin.Post("/api/books", new { title = "Book" }).Expect(Created)).Id();
    }

    private async Task<long> Visitor()
    {
        long role = (await Admin
            .Post($"/api/institutions/{InstitutionId}/visitor-roles",
                new { name = "Reader", requiresGrade = false, maxDays = 7, maxActiveLoans = 5, overdueBlockThreshold = 1, graceDays = 0 })
            .Expect(Created)).Id();
        return (await Staff.Post($"/api/institutions/{InstitutionId}/visitors", new { name = "Ana", roleId = role }).Expect(Created)).Id();
    }

    private Task<HttpResponseMessage> Activity(string query = "")
    {
        return Staff.Get(Url($"/activity{query}"));
    }

    [Fact]
    public async Task Each_day_counts_loans_returned_copies_and_hand_signed_stock_movements()
    {
        object[] items = [new { bookId = await Book(), quantity = 3 }];
        JsonNode purchase = await Staff.Post(Url("/stock-entries"), new { reason = "PURCHASE", items }).Expect(Created);
        long[] copies = [.. purchase["copies"]!.AsArray().Select(copy => copy!["copyId"].Long())];
        JsonNode loan = await Staff.Post(Url("/loans"), new { visitorId = await Visitor(), copyIds = copies[..2] }).Expect(Created);
        object[] lines = [.. loan["lines"]!.AsArray().Select(line => new { lineId = line!.Id(), outcome = "LOST" })];
        await Librarian.Post(Url($"/loans/{loan.Id()}/resolutions"), new { lines }).Expect(OK);
        await Librarian.Post(Url("/stock-exits"), new { reason = "DISCARD", copyIds = new[] { copies[2] } }).Expect(Created);
        object[] donated = [new { bookId = await Book(), quantity = 1 }];
        await Staff.Post(Url("/stock-entries"), new { reason = "DONATION", items = donated }).Expect(Created);

        // The losses' own exits count as returns, not as exits
        JsonArray days = (await Activity().Expect(OK)).AsArray();
        days.Count.ShouldBe(1);
        days[0]!["loans"].Long().ShouldBe(1);
        days[0]!["returns"].Long().ShouldBe(2);
        days[0]!["entries"].Long().ShouldBe(2);
        days[0]!["exits"].Long().ShouldBe(1);

        (await Activity("?from=2000-01-01&to=2000-12-31").Expect(OK)).AsArray().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_range_is_ordered_and_spans_at_most_fifty_three_weeks()
    {
        await Activity("?from=2026-02-01&to=2026-01-01").Expect(BadRequest);
        await Activity("?from=2025-01-01&to=2026-01-07").Expect(BadRequest);
        await Activity("?from=2025-01-01&to=2026-01-06").Expect(OK);
    }
}
