using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Tassi.Exceptions;

namespace Tassi;

/// <summary>
/// Verification of Tassi webhooks.
/// Header format: <c>Tassi-Signature: t=&lt;unix seconds&gt;,v1=&lt;hex HMAC-SHA256&gt;</c>.
/// The HMAC covers "&lt;t&gt;.&lt;raw body&gt;", so the RAW body must be verified, before any JSON parsing.
/// </summary>
public static class Webhook
{
    /// <summary>Maximum accepted gap between the signature time and now, in seconds (5 minutes).</summary>
    public const int DefaultToleranceSeconds = 300;

    private const string TimestampKey = "t";
    private const string SignatureKey = "v1";

    /// <summary>Verifies the signature, then decodes the event.</summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signatureHeader">The <c>Tassi-Signature</c> header.</param>
    /// <param name="secret">The endpoint secret.</param>
    /// <param name="toleranceSeconds">Maximum accepted age, in seconds.</param>
    /// <param name="now">Current time in Unix seconds (for tests).</param>
    /// <returns>The event: <c>{id, type, created_at, data: {object: {...}}}</c>.</returns>
    /// <exception cref="SignatureVerificationException">The signature is missing, invalid or too old.</exception>
    public static JsonObject ConstructEvent(
        string payload,
        string? signatureHeader,
        string secret,
        int toleranceSeconds = DefaultToleranceSeconds,
        long? now = null) =>
        ConstructEvent(payload, signatureHeader, new[] { secret }, toleranceSeconds, now);

    /// <summary>Verifies the signature against several secrets (old and new during a rotation), then decodes the event.</summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signatureHeader">The <c>Tassi-Signature</c> header.</param>
    /// <param name="secrets">The endpoint secrets: one, or two during a rotation.</param>
    /// <param name="toleranceSeconds">Maximum accepted age, in seconds.</param>
    /// <param name="now">Current time in Unix seconds (for tests).</param>
    /// <returns>The event: <c>{id, type, created_at, data: {object: {...}}}</c>.</returns>
    /// <exception cref="InvalidParametersException">No secret was provided.</exception>
    /// <exception cref="SignatureVerificationException">The signature is missing, invalid or too old.</exception>
    public static JsonObject ConstructEvent(
        string payload,
        string? signatureHeader,
        IEnumerable<string> secrets,
        int toleranceSeconds = DefaultToleranceSeconds,
        long? now = null)
    {
        Verify(payload, signatureHeader, secrets, toleranceSeconds, now);

        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(payload);
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or ArgumentException)
        {
            throw new SignatureVerificationException("Unreadable webhook body: " + e.Message, e);
        }

        if (parsed is not JsonObject root || root["id"] is null || root["type"] is null)
        {
            throw new SignatureVerificationException("The webhook body is not a Tassi event.");
        }

        return root;
    }

    /// <summary>Verifies a webhook signature. Pass the RAW body, before any JSON parsing.</summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signatureHeader">The <c>Tassi-Signature</c> header.</param>
    /// <param name="secret">The endpoint secret.</param>
    /// <param name="toleranceSeconds">Maximum accepted age, in seconds.</param>
    /// <param name="now">Current time in Unix seconds (for tests).</param>
    /// <exception cref="SignatureVerificationException">The signature is missing, invalid or too old.</exception>
    public static void Verify(
        string payload,
        string? signatureHeader,
        string secret,
        int toleranceSeconds = DefaultToleranceSeconds,
        long? now = null) =>
        Verify(payload, signatureHeader, new[] { secret }, toleranceSeconds, now);

    /// <summary>Verifies a webhook signature against several secrets (old and new during a rotation).</summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signatureHeader">The <c>Tassi-Signature</c> header.</param>
    /// <param name="secrets">The endpoint secrets: one, or two during a rotation.</param>
    /// <param name="toleranceSeconds">Maximum accepted age, in seconds.</param>
    /// <param name="now">Current time in Unix seconds (for tests).</param>
    /// <exception cref="InvalidParametersException">No secret was provided.</exception>
    /// <exception cref="SignatureVerificationException">The signature is missing, invalid or too old.</exception>
    public static void Verify(
        string payload,
        string? signatureHeader,
        IEnumerable<string> secrets,
        int toleranceSeconds = DefaultToleranceSeconds,
        long? now = null)
    {
        var candidates = secrets.Where(secret => !string.IsNullOrEmpty(secret)).ToList();
        if (candidates.Count == 0)
        {
            throw new InvalidParametersException("No webhook secret provided.");
        }

        var (timestamp, signatures) = ParseHeader(signatureHeader ?? string.Empty);

        var current = now ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Math.Abs(current - timestamp) > toleranceSeconds)
        {
            throw new SignatureVerificationException(
                "Timestamp outside tolerance: webhook too old, replayed, or server clock out of sync.");
        }

        foreach (var secret in candidates)
        {
            var expected = Sign(payload, timestamp, secret);
            if (signatures.Any(signature => ConstantTimeEquals(expected, signature)))
            {
                return;
            }
        }

        throw new SignatureVerificationException(
            "Invalid signature: wrong secret, or body modified before verification (the raw body is required).");
    }

    /// <summary>Computes the expected signature. Also useful for writing tests.</summary>
    /// <param name="payload">The raw body.</param>
    /// <param name="timestamp">Unix seconds.</param>
    /// <param name="secret">The endpoint secret.</param>
    /// <returns>The lowercase hex HMAC-SHA256 of "timestamp.payload".</returns>
    public static string Sign(string payload, long timestamp, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var message = timestamp.ToString(CultureInfo.InvariantCulture) + "." + payload;
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));

        var hex = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
        {
            hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }

        return hex.ToString();
    }

    /// <summary>Builds a complete <c>Tassi-Signature</c> header value, to test your own webhook handler.</summary>
    /// <param name="payload">The raw body.</param>
    /// <param name="timestamp">Unix seconds.</param>
    /// <param name="secret">The endpoint secret.</param>
    /// <returns>The header value.</returns>
    public static string SignatureHeader(string payload, long timestamp, string secret) =>
        TimestampKey + "=" + timestamp.ToString(CultureInfo.InvariantCulture) + "," + SignatureKey + "=" + Sign(payload, timestamp, secret);

    private static (long Timestamp, List<string> Signatures) ParseHeader(string header)
    {
        long? timestamp = null;
        var signatures = new List<string>();

        foreach (var part in header.Split(','))
        {
            var separator = part.IndexOf('=');
            if (separator == -1)
            {
                continue;
            }

            var key = part.Substring(0, separator).Trim();
            var value = part.Substring(separator + 1).Trim();
            if (key == TimestampKey && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
            {
                timestamp = seconds;
            }
            else if (key == SignatureKey && value.Length > 0)
            {
                signatures.Add(value.ToLowerInvariant());
            }
        }

        if (timestamp is null || signatures.Count == 0)
        {
            throw new SignatureVerificationException("Tassi-Signature header missing or malformed.");
        }

        return (timestamp.Value, signatures);
    }

    /// <summary>Constant-time comparison, so the response time leaks nothing about the expected signature.</summary>
    private static bool ConstantTimeEquals(string expected, string received)
    {
        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(received);
        var difference = a.Length ^ b.Length;
        for (var i = 0; i < a.Length && i < b.Length; i++)
        {
            difference |= a[i] ^ b[i];
        }

        return difference == 0;
    }
}
