using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;

namespace Api.IntegrationTests;

// SpringLMS backdates these loans with SQL; here the API's clock moves instead. The owner of a new
// organization does everything, as roles are not the point.
public class LoanClockTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly CookieContainer _cookies = new();
    private HttpClient _client = null!;
    private long _institution;
    private long _library;
    private long _role;

    public async ValueTask InitializeAsync()
    {
        _client = factory.CreateDefaultClient(new CookieContainerHandler(_cookies));
        string name = Guid.NewGuid().ToString("N")[..12];
        await Send(HttpMethod.Post, "/api/auth/register", new { organizationName = name, username = name, fullName = "Owner", password = "Test-pass-123" }, Created);
        await Send(HttpMethod.Post, "/api/auth/login", new { username = name, password = "Test-pass-123" }, OK);
        _institution = (await Send(HttpMethod.Post, "/api/institutions", new { name = "School", timeZone = "America/Lima" }, Created))["id"]!.GetValue<long>();
        _library = await Library("Main");
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<JsonNode> Send(HttpMethod method, string url, object? body, HttpStatusCode status)
    {
        HttpRequestMessage request = new(method, url) { Content = body is null ? null : JsonContent.Create(body) };
        if (method != HttpMethod.Get)
        {
            if (_cookies.GetCookies(_client.BaseAddress!)["XSRF-TOKEN"] is null)
            {
                (await _client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken)).Dispose();
            }
            request.Headers.Add("X-XSRF-TOKEN", _cookies.GetCookies(_client.BaseAddress!)["XSRF-TOKEN"]!.Value);
        }
        using HttpResponseMessage response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(status, $"{method} {url}: {text}");
        return text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!;
    }

    private Task<JsonNode> Get(string url)
    {
        return Send(HttpMethod.Get, url, null, OK);
    }

    private Task<JsonNode> Post(string url, object body, HttpStatusCode status = Created)
    {
        return Send(HttpMethod.Post, url, body, status);
    }

    private async Task<long> Library(string name)
    {
        return (await Post($"/api/institutions/{_institution}/libraries", new { name }))["id"]!.GetValue<long>();
    }

    private async Task<long> Visitor(string name = "Ana", int graceDays = 0)
    {
        if (_role == 0)
        {
            object role = new { name = "Reader", requiresGrade = false, maxDays = 7, maxActiveLoans = 5, overdueBlockThreshold = 1, graceDays };
            _role = (await Post($"/api/institutions/{_institution}/visitor-roles", role))["id"]!.GetValue<long>();
        }
        return (await Post($"/api/institutions/{_institution}/visitors", new { name, roleId = _role }))["id"]!.GetValue<long>();
    }

    private async Task<long[]> Copies(int count, long? library = null)
    {
        long book = (await Post("/api/books", new { title = "Book" }))["id"]!.GetValue<long>();
        JsonNode entry = await Post($"/api/libraries/{library ?? _library}/stock-entries", new { reason = "PURCHASE", items = new[] { new { bookId = book, quantity = count } } });
        return [.. entry["copies"]!.AsArray().Select(copy => copy!["copyId"]!.GetValue<long>())];
    }

    private Task<JsonNode> Lend(long visitor, long[] copies, long? library = null, HttpStatusCode status = Created)
    {
        return Post($"/api/libraries/{library ?? _library}/loans", new { visitorId = visitor, copyIds = copies }, status);
    }

    private Task<JsonNode> ResolveAll(JsonNode loan, string outcome)
    {
        object[] lines = [.. loan["lines"]!.AsArray().Select(line => new { lineId = line!["id"]!.GetValue<long>(), outcome })];
        return Post($"/api/libraries/{_library}/loans/{loan["id"]}/resolutions", new { lines }, OK);
    }

    private async Task<string> Reputation(long visitor)
    {
        return (await Get($"/api/institutions/{_institution}/visitors/{visitor}"))["reputation"]!.GetValue<string>();
    }

    private static long[] Ids(JsonNode page)
    {
        return [.. page["content"]!.AsArray().Select(item => item!["id"]!.GetValue<long>())];
    }

    [Fact]
    public async Task Late_returns_count_their_days_and_lower_the_reputation()
    {
        long visitor = await Visitor();
        JsonNode loan = await Lend(visitor, await Copies(3));
        (await Reputation(visitor)).ShouldBe("NEW");

        // Seven days to return them, so two days late
        factory.Clock.Advance(TimeSpan.FromDays(9));
        JsonNode resolved = await ResolveAll(loan, "RETURNED");

        resolved["lines"]![0]!["daysLate"]!.GetValue<int>().ShouldBe(2);
        (await Reputation(visitor)).ShouldBe("REGULAR");
    }

    [Fact]
    public async Task Overdue_copies_in_any_library_block_new_loans_once_past_the_grace_days()
    {
        long visitor = await Visitor(graceDays: 2);
        await Lend(visitor, await Copies(1));

        factory.Clock.Advance(TimeSpan.FromDays(8));
        JsonNode open = (await Get($"/api/institutions/{_institution}/visitors/{visitor}"))["openLoans"]![0]!;
        open["overdue"]!.GetValue<long>().ShouldBe(1);
        open["blocking"]!.GetValue<long>().ShouldBe(0);
        await Lend(visitor, await Copies(1));

        factory.Clock.Advance(TimeSpan.FromDays(2));
        await Lend(visitor, await Copies(1), status: Conflict);
        long annex = await Library("Annex");
        JsonNode problem = await Lend(visitor, await Copies(1, annex), annex, Conflict);
        problem["code"]!.GetValue<string>().ShouldBe("OVERDUE_LOANS");
        problem["openLoans"]![0]!["library"]!["id"]!.GetValue<long>().ShouldBe(_library);
        problem["openLoans"]![0]!["blocking"]!.GetValue<long>().ShouldBe(1);
    }

    [Fact]
    public async Task Closed_loans_keep_the_delay_of_their_return_while_open_ones_grow()
    {
        long visitor = await Visitor();
        JsonNode closed = await Lend(visitor, await Copies(1));
        factory.Clock.Advance(TimeSpan.FromDays(9));
        await ResolveAll(closed, "RETURNED");
        JsonNode overdue = await Lend(visitor, await Copies(2));
        factory.Clock.Advance(TimeSpan.FromDays(10));
        JsonNode open = await Lend(await Visitor("Bea"), await Copies(1));

        string loans = $"/api/libraries/{_library}/loans";
        JsonArray own = (await Get($"{loans}?visitorId={visitor}"))["content"]!.AsArray();
        own.Select(loan => loan!["id"]!.GetValue<long>()).ShouldBe([overdue["id"]!.GetValue<long>(), closed["id"]!.GetValue<long>()]);
        own[0]!["status"]!.GetValue<string>().ShouldBe("OVERDUE");
        own[0]!["daysLate"]!.GetValue<int>().ShouldBe(3);
        own[1]!["status"]!.GetValue<string>().ShouldBe("CLOSED");
        own[1]!["daysLate"]!.GetValue<int>().ShouldBe(2);

        Ids(await Get($"{loans}?status=OVERDUE")).ShouldBe([overdue["id"]!.GetValue<long>()]);
        Ids(await Get($"{loans}?status=OPEN&status=OVERDUE")).ShouldBe([open["id"]!.GetValue<long>(), overdue["id"]!.GetValue<long>()]);
        (await Get($"{loans}/summary")).ToJsonString().ShouldBe("""{"open":1,"overdue":1,"closed":1}""");
        Ids(await Get($"/api/institutions/{_institution}/visitors?hasOverdueLoans=true")).ShouldBe([visitor]);
    }

    [Fact]
    public async Task Activity_falls_on_the_library_days_and_a_loans_exits_count_as_returns()
    {
        long[] copies = await Copies(3);
        JsonNode loan = await Lend(await Visitor(), copies[..2]);
        factory.Clock.Advance(TimeSpan.FromDays(3));
        await ResolveAll(loan, "LOST");
        await Post($"/api/libraries/{_library}/stock-exits", new { reason = "DISCARD", copyIds = new[] { copies[2] } });
        await Copies(1);

        JsonArray days = (await Get($"/api/libraries/{_library}/activity")).AsArray();
        days.Count.ShouldBe(2);
        days[0]!.ToJsonString().ShouldContain("""
            "loans":1,"returns":0,"entries":1,"exits":0
            """.Trim());
        days[1]!.ToJsonString().ShouldContain("""
            "loans":0,"returns":2,"entries":1,"exits":1
            """.Trim());
    }
}
