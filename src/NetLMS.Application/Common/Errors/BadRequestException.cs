namespace NetLMS.Application.Common.Errors;

public sealed class BadRequestException(string code, string message, IReadOnlyDictionary<string, object?>? properties = null)
    : AppException(code, message, properties)
{
    public BadRequestException(string message) : this(ErrorCodes.BadRequest, message)
    {
    }
}
