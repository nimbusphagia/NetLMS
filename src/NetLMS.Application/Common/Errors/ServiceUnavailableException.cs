namespace NetLMS.Application.Common.Errors;

public sealed class ServiceUnavailableException(string code, string message) : AppException(code, message);
