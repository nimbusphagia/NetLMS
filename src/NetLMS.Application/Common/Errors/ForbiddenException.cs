namespace NetLMS.Application.Common.Errors;

public sealed class ForbiddenException(string code, string message, IReadOnlyDictionary<string, object?>? properties = null)
    : AppException(code, message, properties)
{
    public ForbiddenException(string message) : this(ErrorCodes.Forbidden, message)
    {
    }
}
