namespace NetLMS.Api.Demo;

// Public demo: visitors enter as one seeded account, with no sign-in, and a few actions refused
public sealed class DemoOptions
{
    public const string Section = "Demo";

    public bool Enabled { get; init; }

    public string Username { get; init; } = "sanmartin.bibliotecario";

    // Per client address and minute
    public int RequestsPerMinute { get; init; } = 180;

    public int WritesPerMinute { get; init; } = 40;

    public int EntriesPerMinute { get; init; } = 5;
}
