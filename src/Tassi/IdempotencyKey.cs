using System;
using System.Text.RegularExpressions;
using Tassi.Exceptions;

namespace Tassi;

/// <summary>
/// Idempotency-Key for POST, PUT and PATCH requests. Sending the same key again makes Tassi
/// return the first result instead of creating a duplicate. The response is stored for 24 h,
/// including a 4xx error. A 5xx is not stored.
/// </summary>
public static class IdempotencyKey
{
    /// <summary>Longest key the API accepts.</summary>
    public const int MaxLength = 255;

    private static readonly Regex UnsafeCharacters = new("[^A-Za-z0-9._-]+", RegexOptions.CultureInvariant);

    /// <summary>A random key.</summary>
    /// <returns>A new random key.</returns>
    public static string Random() => Guid.NewGuid().ToString("D");

    /// <summary>
    /// Stable key for one step of an order: "order-1042-confirm".
    /// After a 4xx error has been fixed, pass <c>attempt = 2</c>: the old key would replay the error for 24 h.
    /// </summary>
    /// <param name="orderReference">Your order reference.</param>
    /// <param name="step">The step, e.g. "create" or "confirm".</param>
    /// <param name="attempt">The attempt number, 1 by default.</param>
    /// <returns>The key.</returns>
    public static string ForOrder(string orderReference, string step, int attempt = 1)
    {
        var safe = UnsafeCharacters.Replace(orderReference ?? string.Empty, "-").Trim('-');
        var suffix = attempt > 1 ? "-" + attempt : string.Empty;

        return Check($"order-{safe}-{step}{suffix}");
    }

    /// <summary>Checks a key and returns it.</summary>
    /// <param name="key">The key to check.</param>
    /// <returns>The same key.</returns>
    /// <exception cref="InvalidParametersException">The key is empty or longer than 255 characters.</exception>
    public static string Check(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > MaxLength)
        {
            throw new InvalidParametersException("An Idempotency-Key must be between 1 and 255 characters long.");
        }

        return key;
    }
}
