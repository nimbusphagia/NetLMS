using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public class AuthFlowTest : FlowTest
{
    [Fact]
    public async Task Login_sets_an_http_only_session_cookie_and_returns_no_password()
    {
        ApiClient client = Anonymous();

        JsonNode me = await client.Login(Username("admin"), Password).Expect(OK);

        me["username"].Text().ShouldBe(Username("admin"));
        me["role"].Text().ShouldBe("ADMIN");
        me["password"].ShouldBeNull();
        me["passwordHash"].ShouldBeNull();
        client.Cookies.GetAllCookies().ShouldContain(cookie => cookie.HttpOnly);
    }

    [Theory]
    [InlineData("admin", "wrong-password")]
    [InlineData("ghost", "whatever")]
    [InlineData("inactive", Password)]
    public async Task Login_fails_with_401(string name, string password)
    {
        JsonNode inactive = await Owner
            .Post("/api/accounts", new { username = Username("inactive"), fullName = "inactive", password = Password, role = "STAFF", institutionId = InstitutionId })
            .Expect(Created);
        await Owner.Patch($"/api/accounts/{inactive.Id()}/deactivate").Expect(OK);

        await Anonymous().Login(Username(name), password).Expect(Unauthorized);
    }

    [Fact]
    public async Task Requests_without_a_session_are_401()
    {
        ApiClient anonymous = Anonymous();

        await anonymous.Get("/api/books").ExpectError(Unauthorized, "UNAUTHORIZED");
        await anonymous.Post("/api/authors", new { firstName = "Gabriel" }).ExpectError(Unauthorized, "UNAUTHORIZED");
    }

    [Fact]
    public async Task Health_is_open_without_a_session()
    {
        await Anonymous().Get("/actuator/health").Expect(OK);
    }

    [Fact]
    public async Task Login_without_csrf_is_forbidden()
    {
        await Anonymous()
            .Send(HttpMethod.Post, "/api/auth/login", new { username = Username("admin"), password = Password }, csrf: false)
            .ExpectError(Forbidden, "CSRF_INVALID");
    }

    [Fact]
    public async Task Changing_the_password_signs_out_the_other_sessions()
    {
        ApiClient session = await SignIn("admin", Password);
        ApiClient other = await SignIn("admin", Password);

        await session.Post("/api/auth/password", new { currentPassword = Password, newPassword = "Another-pass-456" }).Expect(OK);

        await session.Get("/api/auth/me").Expect(OK);
        await other.Get("/api/auth/me").Expect(Unauthorized);
    }

    [Fact]
    public async Task Demo_entry_is_not_found_outside_the_demo()
    {
        await Anonymous().Post("/api/auth/demo").Expect(NotFound);

        JsonNode me = await Anonymous().Login(Username("admin"), Password).Expect(OK);
        me["demo"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public async Task Username_is_case_insensitive()
    {
        JsonNode me = await Anonymous().Login(Username("admin").ToUpperInvariant(), Password).Expect(OK);

        me["username"].Text().ShouldBe(Username("admin"));
    }
}
