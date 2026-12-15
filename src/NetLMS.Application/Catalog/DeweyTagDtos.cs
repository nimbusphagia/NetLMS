using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record DeweyTagResponse(long Id, string Code, string? Name, string? Description);

public static class DeweyTagMappings
{
    public static DeweyTagResponse ToResponse(this DeweyTag tag)
    {
        return new(tag.Id, tag.Code, tag.Name, tag.Description);
    }
}
