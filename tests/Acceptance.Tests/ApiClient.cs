using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Acceptance.Tests;

// A browser of its own: each account keeps its session and CSRF cookies apart from the others
public sealed class ApiClient : IDisposable
{
    public static readonly Uri BaseUrl = new(Environment.GetEnvironmentVariable("BASE_URL") ?? "http://localhost:8080");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _http;

    // The backend counts its rate limits per client address, which it reads from X-Forwarded-For
    public ApiClient(string? address = null)
    {
        _http = new HttpClient(new HttpClientHandler { CookieContainer = Cookies }) { BaseAddress = BaseUrl };
        if (address is not null)
        {
            _http.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        }
    }

    public CookieContainer Cookies { get; } = new();

    public Task<HttpResponseMessage> Login(string username, string password)
    {
        return Post("/api/auth/login", new { username, password });
    }

    public Task<HttpResponseMessage> Get(string url)
    {
        return Send(HttpMethod.Get, url);
    }

    public Task<HttpResponseMessage> Post(string url, object? body = null)
    {
        return Send(HttpMethod.Post, url, body);
    }

    public Task<HttpResponseMessage> Put(string url, object? body = null)
    {
        return Send(HttpMethod.Put, url, body);
    }

    public Task<HttpResponseMessage> Patch(string url, object? body = null)
    {
        return Send(HttpMethod.Patch, url, body);
    }

    public Task<HttpResponseMessage> Delete(string url)
    {
        return Send(HttpMethod.Delete, url);
    }

    // A string body is sent as raw JSON, to send what a serializer would never write
    public async Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null, bool csrf = true)
    {
        HttpRequestMessage request = new(method, url);
        if (body is string json)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        else if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }
        if (csrf && method != HttpMethod.Get)
        {
            request.Headers.Add("X-XSRF-TOKEN", await CsrfToken());
        }
        return await _http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // Any response sets the token cookie when missing, and logging in clears it
    private async Task<string> CsrfToken()
    {
        Cookie? token = Cookies.GetCookies(BaseUrl)["XSRF-TOKEN"];
        if (token is null)
        {
            (await Get("/api/auth/me")).Dispose();
            token = Cookies.GetCookies(BaseUrl)["XSRF-TOKEN"]!;
        }
        return token.Value;
    }

    public void Dispose()
    {
        _http.Dispose();
    }
}
