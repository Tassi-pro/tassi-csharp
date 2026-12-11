using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 409 on a request sent with an Idempotency-Key: the same key is still being processed.</summary>
public class IdempotencyException : ConflictException
{
    /// <inheritdoc/>
    public IdempotencyException(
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
