namespace NetLMS.Application.Common;

public static class Text
{
    // Optional fields come back as null when left blank
    public static string? TrimToNull(this string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
