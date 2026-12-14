using System.Text.Json.Nodes;

namespace Acceptance.Tests;

// Runs alone against a backend in demo mode (DEMO_ENABLED=true) with the demo seed loaded and
// X-Forwarded-For trusted; DEMO_USERNAME here must match the backend's. A demo refuses sign-up, so
// these tests use the seeded account instead of their own organization. The demo account going
// missing or inactive needs the database, so that case stays in each backend's own tests.
public class DemoFlowTest : IDisposable
{
    public static bool DemoTarget => Environment.GetEnvironmentVariable("DEMO_USERNAME") is not null;

    private static readonly string DemoUsername = Environment.GetEnvironmentVariable("DEMO_USERNAME") ?? "";
    private static readonly int EntriesPerMinute = int.Parse(Environment.GetEnvironmentVariable("DEMO_RATE_LIMIT_ENTRIES") ?? "5");
    private static int _addresses;

    private readonly List<ApiClient> _clients = [];

    // Each test comes from its own address, so the rate limits of one never reach another
    private readonly string _address = $"10.{Random.Shared.Next(256)}.{Random.Shared.Next(256)}.{Interlocked.Increment(ref _addresses) % 256}";

    private ApiClient Client(string? address = null)
    {
        ApiClient client = new(address ?? _address);
        _clients.Add(client);
        return client;
    }

    private async Task<ApiClient> EnterDemo()
    {
        ApiClient client = Client();
        await client.Post("/api/auth/demo").Expect(OK);
        return client;
    }

    [Fact(SkipUnless = nameof(DemoTarget), Skip = "Needs a backend in demo mode")]
    public async Task Demo_entry_signs_in_as_the_demo_account()
    {
        ApiClient client = Client();

        JsonNode entered = await client.Post("/api/auth/demo").Expect(OK);
        entered["username"].Text().ShouldBe(DemoUsername);
        entered["demo"]!.GetValue<bool>().ShouldBeTrue();

        JsonNode me = await client.Get("/api/auth/me").Expect(OK);
        me["username"].Text().ShouldBe(DemoUsername);
        me["demo"]!.GetValue<bool>().ShouldBeTrue();
    }

    [Theory(SkipUnless = nameof(DemoTarget), Skip = "Needs a backend in demo mode")]
    [InlineData("POST", "/api/auth/login")]
    [InlineData("POST", "/api/auth/register")]
    [InlineData("POST", "/api/auth/password")]
    [InlineData("POST", "/api/accounts")]
    [InlineData("PUT", "/api/accounts/1")]
    [InlineData("PATCH", "/api/accounts/1/deactivate")]
    [InlineData("POST", "/api/accounts/1/password-reset")]
    [InlineData("POST", "/api/institutions")]
    [InlineData("PUT", "/api/institutions/1")]
    [InlineData("PATCH", "/api/institutions/1/deactivate")]
    [InlineData("POST", "/api/institutions/1/libraries")]
    [InlineData("PATCH", "/api/libraries/1/deactivate")]
    [InlineData("PATCH", "/api/libraries/1/activate")]
    public async Task Actions_that_would_break_the_demo_are_refused(string method, string path)
    {
        ApiClient client = await EnterDemo();

        await client.Send(new HttpMethod(method), path, "{}").ExpectError(Forbidden, "DEMO_RESTRICTED");
    }

    [Fact(SkipUnless = nameof(DemoTarget), Skip = "Needs a backend in demo mode")]
    public async Task The_rest_of_the_app_still_works()
    {
        ApiClient client = await EnterDemo();
        long institution = (await client.Get("/api/auth/me").Expect(OK))["institutionId"].Long();

        await client.Get("/api/accounts").Expect(OK);
        await client.Post($"/api/institutions/{institution}/authors", new { firstName = "Gabriel" }).Expect(Created);
    }

    [Fact(SkipUnless = nameof(DemoTarget), Skip = "Needs a backend in demo mode")]
    public async Task Demo_entries_are_limited_per_address()
    {
        // The counts start over each minute, so a run near its end would see them reset midway
        int second = DateTime.UtcNow.Second;
        if (second > 45)
        {
            await Task.Delay(TimeSpan.FromSeconds(61 - second), TestContext.Current.CancellationToken);
        }
        ApiClient client = Client();
        for (int i = 0; i < EntriesPerMinute; i++)
        {
            await client.Post("/api/auth/demo").Expect(OK);
        }

        using HttpResponseMessage limited = await client.Post("/api/auth/demo");
        limited.Headers.RetryAfter.ShouldNotBeNull();
        await Task.FromResult(limited).ExpectError(TooManyRequests, "RATE_LIMITED");

        // Another client is not affected
        await Client($"10.255.255.{Random.Shared.Next(256)}").Post("/api/auth/demo").Expect(OK);
    }

    public void Dispose()
    {
        _clients.ForEach(client => client.Dispose());
    }
}
