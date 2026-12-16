using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;

namespace Api.IntegrationTests;

// The demo account is missing while the nightly reset reloads the seed, which an HTTP suite cannot
// arrange; the demo host shares the database with the regular one, which sets the account up
public class DemoTests(ApiFactory factory)
{
    private readonly string _demoUsername = Guid.NewGuid().ToString("N")[..12];

    [Fact]
    public async Task Demo_entry_is_unavailable_while_the_demo_account_is_missing_or_inactive()
    {
        using WebApplicationFactory<Program> demo = factory.WithWebHostBuilder(builder => builder
            .UseSetting("Demo:Enabled", "true")
            .UseSetting("Demo:Username", _demoUsername));
        using Session visitor = new(demo);
        (await visitor.Send(HttpMethod.Post, "/api/auth/demo", null, ServiceUnavailable))["code"]!.GetValue<string>().ShouldBe("DEMO_UNAVAILABLE");

        using Session owner = new(factory);
        string name = Guid.NewGuid().ToString("N")[..12];
        await owner.Send(HttpMethod.Post, "/api/auth/register", new { organizationName = name, username = name, fullName = "Owner", password = "Test-pass-123" }, Created);
        await owner.Send(HttpMethod.Post, "/api/auth/login", new { username = name, password = "Test-pass-123" }, OK);
        long institution = (await owner.Send(HttpMethod.Post, "/api/institutions", new { name = "School", timeZone = "America/Lima" }, Created))["id"]!.GetValue<long>();
        object account = new { username = _demoUsername, fullName = "Demo", password = "Test-pass-123", role = "LIBRARIAN", institutionId = institution };
        long id = (await owner.Send(HttpMethod.Post, "/api/accounts", account, Created))["id"]!.GetValue<long>();
        await owner.Send(HttpMethod.Patch, $"/api/accounts/{id}/deactivate", null, OK);

        (await visitor.Send(HttpMethod.Post, "/api/auth/demo", null, ServiceUnavailable))["code"]!.GetValue<string>().ShouldBe("DEMO_UNAVAILABLE");
    }

    private sealed class Session(WebApplicationFactory<Program> host, CookieContainer cookies) : IDisposable
    {
        private readonly CookieContainer _cookies = cookies;
        private readonly HttpClient _client = host.CreateDefaultClient(new CookieContainerHandler(cookies));

        public Session(WebApplicationFactory<Program> host) : this(host, new())
        {
        }

        public async Task<JsonNode> Send(HttpMethod method, string url, object? body, HttpStatusCode status)
        {
            // The CSRF cookie comes with any response
            if (_cookies.GetCookies(_client.BaseAddress!)["XSRF-TOKEN"] is null)
            {
                (await _client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken)).Dispose();
            }
            HttpRequestMessage request = new(method, url) { Content = body is null ? null : JsonContent.Create(body) };
            request.Headers.Add("X-XSRF-TOKEN", _cookies.GetCookies(_client.BaseAddress!)["XSRF-TOKEN"]!.Value);
            using HttpResponseMessage response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
            string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            response.StatusCode.ShouldBe(status, $"{method} {url}: {text}");
            return text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!;
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
