using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Api.IntegrationTests;

// The JSON the Angular client was written against, as SpringLMS answers it
public class ContractTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<JsonNode> Expect(Task<HttpResponseMessage> pending, System.Net.HttpStatusCode status, string? mediaType = "application/json")
    {
        using HttpResponseMessage response = await pending;
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(status, body);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(mediaType);
        return JsonNode.Parse(body)!;
    }

    private async Task<JsonNode> Problem(Task<HttpResponseMessage> pending, System.Net.HttpStatusCode status, string code)
    {
        JsonNode problem = await Expect(pending, status, "application/problem+json");
        problem["code"]!.GetValue<string>().ShouldBe(code);
        return problem;
    }

    [Fact]
    public async Task Health_responds_ok()
    {
        (await _client.GetAsync("/health", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(OK);
    }

    [Fact]
    public async Task Pages_have_springs_shape_with_enums_as_text_and_instants_in_utc()
    {
        JsonNode page = await Expect(_client.GetAsync("/test/items?size=2&sort=kind,desc&sort=name", TestContext.Current.CancellationToken), OK);

        page["page"]!.ToJsonString().ShouldBe("""{"size":2,"number":0,"totalElements":3,"totalPages":2}""");
        JsonNode first = page["content"]![0]!;
        first["name"]!.GetValue<string>().ShouldBe("Bea");
        first["kind"]!.GetValue<string>().ShouldBe("RETURNED_DAMAGED");
        first["createdAt"]!.GetValue<string>().ShouldBe("2026-12-14T15:30:00.123456Z");
        page["content"]![1]!["createdAt"]!.GetValue<string>().ShouldBe("2026-12-14T15:30:00Z");

        JsonNode second = await Expect(_client.GetAsync("/test/items?page=1&size=2&sort=name", TestContext.Current.CancellationToken), OK);
        second["page"]!.ToJsonString().ShouldBe("""{"size":2,"number":1,"totalElements":3,"totalPages":2}""");
        second["content"]![0]!["name"]!.GetValue<string>().ShouldBe("Cris");

        JsonNode filtered = await Expect(_client.GetAsync("/test/items?kind=RETURNED_DAMAGED&page=-1&size=0", TestContext.Current.CancellationToken), OK);
        filtered["content"]!.AsArray().Count.ShouldBe(1);
        filtered["page"]!["size"]!.GetValue<int>().ShouldBe(20);
        await Problem(_client.GetAsync("/test/items?kind=Nope", TestContext.Current.CancellationToken), BadRequest, "BAD_REQUEST");
        await Problem(_client.GetAsync("/test/items?sort=createdAt", TestContext.Current.CancellationToken), BadRequest, "BAD_REQUEST");
        await Problem(_client.GetAsync("/test/items?sort=name,sideways", TestContext.Current.CancellationToken), BadRequest, "BAD_REQUEST");
    }

    [Fact]
    public async Task Validation_reports_one_message_per_field_under_its_json_name()
    {
        JsonNode problem = await Problem(
            _client.PostAsJsonAsync("/test/items", new { name = "", lines = new[] { new { bookId = (long?)1 }, new { bookId = (long?)null } } }, TestContext.Current.CancellationToken),
            BadRequest, "VALIDATION_FAILED");

        problem["errors"]!.ToJsonString().ShouldBe("""{"name":"Name is missing","lines[1].bookId":"Book is missing"}""");
        problem["instance"]!.GetValue<string>().ShouldBe("/test/items");

        StringContent malformed = new("""{"name":""", System.Text.Encoding.UTF8, "application/json");
        (await Problem(_client.PostAsync("/test/items", malformed, TestContext.Current.CancellationToken), BadRequest, "BAD_REQUEST"))["errors"].ShouldBeNull();
    }

    [Fact]
    public async Task Errors_are_problems_with_a_code()
    {
        JsonNode conflict = await Problem(_client.GetAsync("/test/conflict", TestContext.Current.CancellationToken), Conflict, "LOAN_LIMIT_EXCEEDED");
        conflict["detail"]!.GetValue<string>().ShouldBe("Too many loans");
        conflict["openLoans"]!.GetValue<int>().ShouldBe(3);

        JsonNode crash = await Problem(_client.GetAsync("/test/crash", TestContext.Current.CancellationToken), InternalServerError, "INTERNAL_ERROR");
        crash["detail"]!.GetValue<string>().ShouldBe("Internal server error");
        // Like any endpoint without its own rule, as SpringLMS answers outside its public paths
        await Problem(_client.GetAsync("/test/nothing", TestContext.Current.CancellationToken), Unauthorized, "UNAUTHORIZED");
    }
}
