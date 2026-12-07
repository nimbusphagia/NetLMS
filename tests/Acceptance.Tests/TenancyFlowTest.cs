using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public class TenancyFlowTest : FlowTest
{
    // Isolation

    [Fact]
    public async Task Client_accounts_only_reach_libraries_of_their_institution()
    {
        long own = await Library(InstitutionId);
        long other = await Library(await Institution("Other school"));

        await Staff.Get($"/api/libraries/{own}/shelves").Expect(OK);
        await Staff.Get($"/api/libraries/{other}/shelves").ExpectError(NotFound, "NOT_FOUND");
        await Librarian.Get($"/api/libraries/{other}/shelves").Expect(NotFound);
        await Admin.Get($"/api/libraries/{other}/shelves").Expect(OK);
    }

    [Fact]
    public async Task Organizations_are_isolated_from_each_other()
    {
        long ownLibrary = await Library(InstitutionId);
        ApiClient foreign = await RegisterOrganization("foreign");
        JsonNode foreignInstitution = await foreign
            .Post("/api/institutions", new { name = "Foreign school", timeZone = "America/Lima" })
            .Expect(Created);
        JsonNode foreignLibrary = await foreign
            .Post($"/api/institutions/{foreignInstitution.Id()}/libraries", new { name = "Foreign" })
            .Expect(Created);

        await Owner.Get($"/api/libraries/{foreignLibrary.Id()}").Expect(NotFound);
        await Admin.Get($"/api/institutions/{foreignInstitution.Id()}").Expect(NotFound);
        JsonNode libraries = await Owner.Get("/api/libraries").Expect(OK);
        libraries.AsArray().Select(library => library!.Id()).ShouldBe([ownLibrary]);
    }

    [Fact]
    public async Task Library_list_of_a_client_account_ignores_other_institutions()
    {
        await Library(InstitutionId, "Main");
        long other = await Institution("Other school");
        await Library(other, "Annex");

        JsonNode libraries = await Staff.Get($"/api/libraries?institutionId={other}").Expect(OK);

        libraries.AsArray().Values("name").ShouldBe(["Main"]);
    }

    // Roles

    [Fact]
    public async Task Only_admins_create_libraries()
    {
        await Librarian
            .Post($"/api/institutions/{InstitutionId}/libraries", new { name = "X" })
            .ExpectError(Forbidden, "REQUIRES_ADMIN");
    }

    // Accounts

    [Fact]
    public async Task Librarian_creates_staff_of_their_institution_only()
    {
        JsonNode staff = await Librarian
            .Post("/api/accounts", new { username = Username("new-staff"), fullName = "New", password = Password, role = "STAFF", institutionId = InstitutionId })
            .Expect(Created);
        staff["mustChangePassword"]!.GetValue<bool>().ShouldBeTrue();

        await Librarian
            .Post("/api/accounts", new { username = Username("new-lib"), fullName = "New", password = Password, role = "LIBRARIAN", institutionId = InstitutionId })
            .ExpectError(Forbidden, "REQUIRES_ADMIN");

        long other = await Institution("Other school");
        await Librarian
            .Post("/api/accounts", new { username = Username("x"), fullName = "New", password = Password, role = "STAFF", institutionId = other })
            .Expect(NotFound);
    }

    [Fact]
    public async Task Only_the_owner_manages_admin_accounts()
    {
        object admin = new { username = Username("admin-2"), fullName = "New", password = Password, role = "ADMIN" };
        await Admin.Post("/api/accounts", admin).ExpectError(Forbidden, "REQUIRES_OWNER");
        JsonNode otherAdmin = await Owner.Post("/api/accounts", admin).Expect(Created);

        await Admin
            .Post($"/api/accounts/{otherAdmin.Id()}/password-reset", new { newPassword = "Taken-over-789" })
            .ExpectError(Forbidden, "REQUIRES_OWNER");

        JsonNode librarians = await Admin.Get("/api/accounts?role=LIBRARIAN").Expect(OK);
        await Admin
            .Put($"/api/accounts/{librarians.Ids().Single()}", new { fullName = "Promoted", role = "ADMIN" })
            .ExpectError(Forbidden, "REQUIRES_OWNER");
    }

    [Theory]
    [InlineData("STAFF")]
    [InlineData("LIBRARIAN")]
    public async Task Client_roles_require_an_institution(string role)
    {
        await Admin
            .Post("/api/accounts", new { username = Username("x"), fullName = "X", password = Password, role })
            .Expect(BadRequest);
    }

    [Fact]
    public async Task Accounts_with_a_pending_password_change_can_only_change_it()
    {
        await Owner
            .Post("/api/accounts", new { username = Username("fresh"), fullName = "fresh", password = Password, role = "STAFF", institutionId = InstitutionId })
            .Expect(Created);
        ApiClient fresh = await SignIn("fresh", Password);

        await fresh.Get("/api/libraries").ExpectError(Forbidden, "PASSWORD_CHANGE_REQUIRED");
        await fresh.Get("/api/auth/me").Expect(OK);
        JsonNode me = await fresh
            .Post("/api/auth/password", new { currentPassword = Password, newPassword = "Another-pass-456" })
            .Expect(OK);
        me["mustChangePassword"]!.GetValue<bool>().ShouldBeFalse();
        await fresh.Get("/api/libraries").Expect(OK);
    }
}
