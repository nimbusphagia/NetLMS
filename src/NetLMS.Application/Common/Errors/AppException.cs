namespace NetLMS.Application.Common.Errors;

// Properties become extra members of the problem body, for data the client acts on
public abstract class AppException(string code, string message, IReadOnlyDictionary<string, object?>? properties = null)
    : Exception(message)
{
    public string Code { get; } = code;

    public IReadOnlyDictionary<string, object?> Properties { get; } = properties ?? new Dictionary<string, object?>();
}
