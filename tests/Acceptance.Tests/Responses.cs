using System.Net;
using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public static class Responses
{
    public static async Task<JsonNode> Expect(this Task<HttpResponseMessage> pending, HttpStatusCode status)
    {
        using HttpResponseMessage response = await pending;
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(status, $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {body}");
        return body.Length == 0 ? new JsonObject() : JsonNode.Parse(body)!;
    }

    // Errors keep one shape, with a code the client switches on
    public static async Task<JsonNode> ExpectError(this Task<HttpResponseMessage> pending, HttpStatusCode status, string code)
    {
        using HttpResponseMessage response = await pending;
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(status, $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {body}");
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        JsonNode problem = JsonNode.Parse(body)!;
        problem["code"].Text().ShouldBe(code);
        return problem;
    }

    public static long Long(this JsonNode? node)
    {
        return node!.GetValue<long>();
    }

    public static string? Text(this JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    public static long Id(this JsonNode node)
    {
        return node["id"].Long();
    }

    public static JsonArray Content(this JsonNode page)
    {
        return page["content"]!.AsArray();
    }

    public static long[] Ids(this JsonNode page)
    {
        return [.. page.Content().Select(item => item!.Id())];
    }

    public static string?[] Values(this JsonArray items, string property)
    {
        return [.. items.Select(item => item![property].Text())];
    }
}
