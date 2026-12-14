namespace NetLMS.Application.Common.Errors;

public sealed class ConflictException(string code, string message, IReadOnlyDictionary<string, object?>? properties = null)
    : AppException(code, message, properties)
{
    public ConflictException(string message) : this(ErrorCodes.Conflict, message)
    {
    }
}
