namespace NetLMS.Application.Common.Errors;

public sealed class UnauthorizedException(string message) : AppException(ErrorCodes.Unauthorized, message);
