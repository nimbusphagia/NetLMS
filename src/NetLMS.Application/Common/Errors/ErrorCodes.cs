namespace NetLMS.Application.Common.Errors;

// Copied from SpringLMS: the client switches on these
public static class ErrorCodes
{
    public const string BadRequest = "BAD_REQUEST";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string ConcurrentModification = "CONCURRENT_MODIFICATION";
    public const string InternalError = "INTERNAL_ERROR";

    public static string ForStatus(int status)
    {
        return status switch
        {
            400 => BadRequest,
            401 => Unauthorized,
            403 => Forbidden,
            404 => NotFound,
            409 => Conflict,
            500 => InternalError,
            _ => $"HTTP_{status}",
        };
    }
}
