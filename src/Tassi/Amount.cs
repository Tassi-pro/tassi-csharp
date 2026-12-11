using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tassi;

/// <summary>
/// Amounts as decimal strings ("11.35"), never as floats.
/// The API returns most amounts as strings; the wallet balances it returns as numbers
/// are converted by the library with <see cref="Normalize"/>.
/// </summary>
public static class Amount
{
    private const int CentsPerUnit = 100;
    private const int MaxDecimals = 2;

    private static readonly Regex Pattern = new(@"^(-?)(\d+)(?:\.(\d+))?$", RegexOptions.CultureInvariant);

    /// <summary>Converts an amount received from the API to a string. Numbers are rounded to the cent.</summary>
    /// <param name="value">A string, a number, a <see cref="JsonNode"/> holding one of them, or null.</param>
    /// <returns>The amount as a decimal string, or null.</returns>
    public static string? Normalize(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case string text:
                return text;
            case JsonNode node:
                return NormalizeJson(node);
            case int or long or short or byte or decimal:
                return FromDecimal(Convert.ToDecimal(value, CultureInfo.InvariantCulture));
            case double or float:
                return FromDecimal(Convert.ToDecimal(value, CultureInfo.InvariantCulture));
            default:
                throw new ArgumentException("Unexpected amount: " + value.GetType().Name, nameof(value));
        }
    }

    /// <summary>"11.35" gives 1135. Compare or add amounts without floats.</summary>
    /// <param name="amount">A decimal string with at most 2 decimals.</param>
    /// <returns>The amount in cents.</returns>
    public static long ToCents(string amount)
    {
        var match = Pattern.Match((amount ?? string.Empty).Trim());
        if (!match.Success)
        {
            throw new ArgumentException($"Invalid amount: \"{amount}\"", nameof(amount));
        }

        var decimals = match.Groups[3].Value.TrimEnd('0');
        if (decimals.Length > MaxDecimals)
        {
            throw new ArgumentException($"Amount with more than 2 decimals: \"{amount}\"", nameof(amount));
        }

        var cents = (long.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) * CentsPerUnit)
            + long.Parse(decimals.PadRight(MaxDecimals, '0'), CultureInfo.InvariantCulture);

        return match.Groups[1].Value == "-" ? -cents : cents;
    }

    /// <summary>1135 gives "11.35".</summary>
    /// <param name="cents">The amount in cents.</param>
    /// <returns>The amount as a decimal string.</returns>
    public static string FromCents(long cents)
    {
        var sign = cents < 0 ? "-" : string.Empty;
        var absolute = Math.Abs(cents);
        var units = absolute / CentsPerUnit;
        var rest = (absolute % CentsPerUnit).ToString(CultureInfo.InvariantCulture).PadLeft(MaxDecimals, '0');

        return $"{sign}{units.ToString(CultureInfo.InvariantCulture)}.{rest}";
    }

    /// <summary>"11.3" equals "11.30".</summary>
    /// <param name="a">First amount.</param>
    /// <param name="b">Second amount.</param>
    /// <returns>True when both amounts are the same, to the cent.</returns>
    public static bool Equals(string a, string b) => ToCents(a) == ToCents(b);

    private static string? NormalizeJson(JsonNode node)
    {
        // Nodes built in code (JsonValue.Create(12.5m)) are not JsonElement-backed: ask for the type we want.
        if (node is JsonValue value)
        {
            if (value.TryGetValue<string>(out var text))
            {
                return text;
            }

            if (value.GetValueKind() == JsonValueKind.Number
                && decimal.TryParse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                return FromDecimal(number);
            }
        }

        throw new ArgumentException("Unexpected amount: " + node.GetValueKind(), nameof(node));
    }

    private static string FromDecimal(decimal value) =>
        FromCents((long)Math.Round(value * CentsPerUnit, 0, MidpointRounding.AwayFromZero));
}
