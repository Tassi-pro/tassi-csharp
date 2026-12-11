using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tassi.Exceptions;

/// <summary>The API answered with an error status. API format: <c>{message, errors, model}</c>.</summary>
public class ApiException : TassiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Human-readable message.</param>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="messages">The messages sent by the API.</param>
    /// <param name="errors">The <c>errors</c> object sent by the API.</param>
    /// <param name="model">The <c>model</c> field sent by the API.</param>
    /// <param name="responseBody">The raw response body.</param>
    public ApiException(
        string message,
        int statusCode,
        IReadOnlyList<string>? messages = null,
        JsonObject? errors = null,
        string? model = null,
        string responseBody = "")
        : base(message)
    {
        StatusCode = statusCode;
        Messages = messages ?? Array.Empty<string>();
        Errors = errors ?? new JsonObject();
        Model = model;
        ResponseBody = responseBody;
    }

    /// <summary>HTTP status code.</summary>
    public int StatusCode { get; }

    /// <summary>The messages sent by the API.</summary>
    public IReadOnlyList<string> Messages { get; }

    /// <summary>The <c>errors</c> object sent by the API, keyed by field.</summary>
    public JsonObject Errors { get; }

    /// <summary>The <c>model</c> field sent by the API, if any.</summary>
    public string? Model { get; }

    /// <summary>The raw response body.</summary>
    public string ResponseBody { get; }

    /// <summary>True when the same request may succeed later.</summary>
    public virtual bool IsTemporary => false;

    /// <summary>Builds the exception matching an error response.</summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="body">Raw response body.</param>
    /// <param name="withIdempotencyKey">
    /// True when the request carried an Idempotency-Key: a 409 then means "same key still in progress".
    /// </param>
    /// <returns>The exception for this status.</returns>
    public static ApiException FromResponse(int statusCode, string body, bool withIdempotencyKey = false)
    {
        var (messages, errors, model) = ParseBody(body);
        var summary = messages.Count > 0
            ? string.Join("; ", messages)
            : $"HTTP error {statusCode} returned by the Tassi API";

        // The details carry the real reason: "Package invalid" alone says nothing.
        var details = ErrorDetails(errors);
        var message = details.Count > 0 ? $"{summary}: {string.Join("; ", details)}" : summary;

        return statusCode switch
        {
            400 => new InvalidRequestException(message, statusCode, messages, errors, model, body),
            401 => new AuthenticationException(message, statusCode, messages, errors, model, body),
            403 => new PermissionException(message, statusCode, messages, errors, model, body),
            404 => new NotFoundException(message, statusCode, messages, errors, model, body),
            409 when withIdempotencyKey => new IdempotencyException(message, statusCode, messages, errors, model, body),
            409 => new ConflictException(message, statusCode, messages, errors, model, body),
            422 => new UnprocessableEntityException(message, statusCode, messages, errors, model, body),
            429 => new RateLimitException(message, statusCode, messages, errors, model, body),
            >= 500 => new ServerException(message, statusCode, messages, errors, model, body),
            _ => new ApiException(message, statusCode, messages, errors, model, body),
        };
    }

    private static (List<string> Messages, JsonObject Errors, string? Model) ParseBody(string body)
    {
        JsonNode? data;
        try
        {
            data = JsonNode.Parse(body);
        }
        catch (Exception e) when (e is JsonException or ArgumentException)
        {
            // Non-JSON body (an HTML error page, for instance): the default message is used.
            return (new List<string>(), new JsonObject(), null);
        }

        if (data is not JsonObject root)
        {
            return (new List<string>(), new JsonObject(), null);
        }

        var messages = ReadMessages(root["message"]);
        var errors = root["errors"] as JsonObject ?? new JsonObject();
        var model = ScalarText(root["model"], stringOnly: true);

        return (messages, errors, model);
    }

    /// <summary>{base: ["..."], weight: ["..."]} gives ["...", "weight: ..."].</summary>
    private static List<string> ErrorDetails(JsonObject errors)
    {
        var details = new List<string>();
        foreach (var pair in errors)
        {
            foreach (var detail in ReadMessages(pair.Value))
            {
                details.Add(pair.Key == "base" ? detail : $"{pair.Key}: {detail}");
            }
        }

        return details;
    }

    private static List<string> ReadMessages(JsonNode? raw)
    {
        if (raw is JsonArray array)
        {
            return array.Select(item => ScalarText(item, stringOnly: false)).OfType<string>().ToList();
        }

        var single = ScalarText(raw, stringOnly: true);

        return single is null ? new List<string>() : new List<string> { single };
    }

    private static string? ScalarText(JsonNode? node, bool stringOnly)
    {
        if (node is not JsonValue value)
        {
            return null;
        }

        var element = value.GetValue<JsonElement>();

        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number when !stringOnly => element.GetRawText(),
            JsonValueKind.True when !stringOnly => "true",
            JsonValueKind.False when !stringOnly => "false",
            _ => null,
        };
    }
}
