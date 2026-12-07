using System.Text.Json.Nodes;

namespace Acceptance.Tests;

// Each test registers its own organization, so tests run in parallel and need no cleanup.
// The server must run with REGISTRATION_OPEN=true. Only two tests run at a time: SpringLMS holds two
// pooled connections while a password change closes sessions, and stalls when many overlap.
public abstract class FlowTest : IAsyncLifetime
{
    protected const string Password = "Test-pass-123";
    private const string InitialPassword = "Initial-pass-123";

    // Usernames are unique across organizations
    private readonly string _prefix = Guid.NewGuid().ToString("N")[..12];
    private readonly List<ApiClient> _clients = [];

    protected ApiClient Owner { get; private set; } = null!;
    protected ApiClient Admin { get; private set; } = null!;
    protected ApiClient Librarian { get; private set; } = null!;
    protected ApiClient Staff { get; private set; } = null!;
    protected long InstitutionId { get; private set; }

    public virtual async ValueTask InitializeAsync()
    {
        Owner = await RegisterOrganization("owner");
        InstitutionId = await Institution("Test school");
        ApiClient[] accounts = await Task.WhenAll(
            Account("admin", "ADMIN"),
            Account("librarian", "LIBRARIAN", InstitutionId),
            Account("staff", "STAFF", InstitutionId));
        (Admin, Librarian, Staff) = (accounts[0], accounts[1], accounts[2]);
    }

    public ValueTask DisposeAsync()
    {
        _clients.ForEach(client => client.Dispose());
        return ValueTask.CompletedTask;
    }

    protected string Username(string name)
    {
        return $"{_prefix}-{name}";
    }

    protected ApiClient Anonymous()
    {
        ApiClient client = new();
        _clients.Add(client);
        return client;
    }

    // Returns the owner of a new organization, signed in
    protected async Task<ApiClient> RegisterOrganization(string owner)
    {
        await Anonymous()
            .Post("/api/auth/register", new { organizationName = Username(owner), username = Username(owner), fullName = owner, password = Password })
            .Expect(Created);
        return await SignIn(owner, Password);
    }

    protected async Task<ApiClient> SignIn(string name, string password)
    {
        ApiClient client = Anonymous();
        await client.Login(Username(name), password).Expect(OK);
        return client;
    }

    protected async Task<long> Institution(string name)
    {
        JsonNode institution = await Owner.Post("/api/institutions", new { name, timeZone = "America/Lima" }).Expect(Created);
        return institution.Id();
    }

    // Created by the owner and signed in, past the password change every new account must make
    protected async Task<ApiClient> Account(string name, string role, long? institutionId = null)
    {
        await Owner
            .Post("/api/accounts", new { username = Username(name), fullName = name, password = InitialPassword, role, institutionId })
            .Expect(Created);
        ApiClient client = await SignIn(name, InitialPassword);
        await client.Post("/api/auth/password", new { currentPassword = InitialPassword, newPassword = Password }).Expect(OK);
        return client;
    }

    protected async Task<long> Library(long institutionId, string name = "Main")
    {
        JsonNode library = await Admin.Post($"/api/institutions/{institutionId}/libraries", new { name }).Expect(Created);
        return library.Id();
    }

    // Sticks on the copy the label it should show
    protected async Task PlaceLabel(long library, long copy)
    {
        JsonNode label = await Staff.Get($"/api/libraries/{library}/copies/{copy}/label").Expect(OK);
        await Staff
            .Post($"/api/libraries/{library}/labels/mark-placed", new { labels = new[] { new { copyId = copy, text = label["text"].Text() } } })
            .Expect(OK);
    }
}
