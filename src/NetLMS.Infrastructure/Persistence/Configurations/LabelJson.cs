using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NetLMS.Infrastructure.Persistence.Configurations;

// Layouts and parts are stored as JSON, named as Spring's jsonb columns name them
internal static class LabelJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
    };

    public static PropertyBuilder<T> IsJson<T>(this PropertyBuilder<T> property) where T : class
    {
        return property.HasConversion(
            value => Serialize(value),
            json => Deserialize<T>(json),
            new ValueComparer<T>((a, b) => Serialize(a) == Serialize(b), value => Serialize(value).GetHashCode(), value => value));
    }

    private static string Serialize<T>(T? value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    private static T Deserialize<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, Options)!;
    }
}
