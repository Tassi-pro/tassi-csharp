using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>HTTP 422: a business rule refuses the request (no route, insufficient funds...).</summary>
public class UnprocessableEntityException : ApiException
{
    /// <inheritdoc/>
    public UnprocessableEntityException(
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
