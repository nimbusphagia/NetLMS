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

    public const string CsrfInvalid = "CSRF_INVALID";
    public const string PasswordChangeRequired = "PASSWORD_CHANGE_REQUIRED";
    public const string RequiresAdmin = "REQUIRES_ADMIN";
    public const string RequiresOwner = "REQUIRES_OWNER";

    public const string OverdueLoans = "OVERDUE_LOANS";
    public const string LoanLimitExceeded = "LOAN_LIMIT_EXCEEDED";
    public const string VisitorHasOpenLoans = "VISITOR_HAS_OPEN_LOANS";

    public const string LabelDataLocked = "LABEL_DATA_LOCKED";

    public const string DemoRestricted = "DEMO_RESTRICTED";
    public const string DemoUnavailable = "DEMO_UNAVAILABLE";
    public const string RateLimited = "RATE_LIMITED";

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

    // REQUIRES_STAFF, REQUIRES_LIBRARIAN, ...
    public static string Requires(string role)
    {
        return $"REQUIRES_{role.ToUpperInvariant()}";
    }
}
