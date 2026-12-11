using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 401: the API key is missing, invalid or revoked.</summary>
public class AuthenticationException : ApiException
{
    /// <inheritdoc/>
    public AuthenticationException(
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
