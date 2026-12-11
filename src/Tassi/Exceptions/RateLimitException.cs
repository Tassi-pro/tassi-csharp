using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 429: too many requests.</summary>
public class RateLimitException : ApiException
{
    /// <inheritdoc/>
    public RateLimitException(
        string message,
        int statusCode,
        IReadOnlyList<string>? messages = null,
        JsonObject? errors = null,
        string? model = null,
        string responseBody = "")
        : base(message, statusCode, messages, errors, model, responseBody)
    {
    }

    /// <inheritdoc/>
    public override bool IsTemporary => true;
}
