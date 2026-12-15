namespace NetLMS.Domain.Catalog;

// Global reference data, read-only for every organization. A book stores its full Dewey number and
// takes the name of the most specific tag that exists (863.64 -> 860).
public sealed class DeweyTag
{
    public long Id { get; init; }

    public required string Code { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }
}
