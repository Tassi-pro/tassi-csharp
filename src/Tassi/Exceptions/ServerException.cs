using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 5xx: the API failed.</summary>
public class ServerException : ApiException
{
    /// <inheritdoc/>
    public ServerException(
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
