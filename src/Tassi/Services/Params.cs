using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tassi.Services;

/// <summary>Reads request parameters (already serialized to JSON) for validation, like PHP's isset/is_numeric.</summary>
internal static class Params
{
    /// <summary>The property of an object, or null when absent, null, or when the parent is not an object.</summary>
    internal static JsonElement? Get(JsonElement? parent, string name)
    {
        if (parent is { ValueKind: JsonValueKind.Object } obj
            && obj.TryGetProperty(name, out var value)
            && value.ValueKind != JsonValueKind.Null)
        {
            return value;
        }

        return null;
    }

    /// <summary>The text of a JSON string node, or null when the node is absent or not a string.</summary>
    internal static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>Absent, null, or an empty string.</summary>
    internal static bool IsBlank(JsonElement? value) => value switch
    {
        null => true,
        { ValueKind: JsonValueKind.String } text => text.GetString()!.Trim().Length == 0,
        _ => false,
    };

    /// <summary>A number, or a numeric string, greater than zero.</summary>
    internal static bool IsPositive(JsonElement? value) => TryNumber(value, out var number) && number > 0;

    /// <summary>A number, or a numeric string, of at least zero.</summary>
    internal static bool IsNonNegative(JsonElement? value) => TryNumber(value, out var number) && number >= 0;

    /// <summary>An integer of at least 1.</summary>
    internal static bool IsPositiveInteger(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.Number } number && number.TryGetInt64(out var integer) && integer >= 1;

    private static bool TryNumber(JsonElement? value, out double number)
    {
        number = 0;

        return value switch
        {
            { ValueKind: JsonValueKind.Number } n => n.TryGetDouble(out number),
            { ValueKind: JsonValueKind.String } s => double.TryParse(
                s.GetString(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out number),
            _ => false,
        };
    }
}
