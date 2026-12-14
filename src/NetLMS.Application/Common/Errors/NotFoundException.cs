namespace NetLMS.Application.Common.Errors;

public sealed class NotFoundException(string code, string message, IReadOnlyDictionary<string, object?>? properties = null)
    : AppException(code, message, properties)
{
    public NotFoundException(string message) : this(ErrorCodes.NotFound, message)
    {
    }
}
