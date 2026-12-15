namespace NetLMS.Domain.Catalog;

// A row of the Malaga author table, global like the Dewey tags. Rows are kept as printed, repeated
// entries and all; Ch and Ll are letters of their own.
public sealed class MalagaEntry
{
    public long Id { get; init; }

    public required string Letter { get; init; }

    public required string Entry { get; init; }

    public string? Qualifier { get; init; }

    public int Number { get; init; }
}
