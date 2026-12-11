using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 409: the resource is in a state that forbids the operation (e.g. a disabled webhook endpoint).</summary>
public class ConflictException : ApiException
{
    /// <inheritdoc/>
    public ConflictException(
        string message,
        int statusCode,
        IReadOnlyList<string>? messages = null,
        JsonObject? errors = null,
        string? model = null,
        string responseBody = "")
        : base(message, statusCode, messages, errors, model, responseBody)
    {
    }
}
