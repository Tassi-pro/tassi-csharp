using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tassi.Exceptions;

namespace Tassi.Http;

/// <summary>JSON helpers shared by the transport and the services.</summary>
internal static class Json
{
    /// <summary>Payloads keep the caller's property names (the API's snake_case) and are not escaped needlessly.</summary>
    internal static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Turns a dictionary, an anonymous object or a <see cref="JsonNode"/> into a JSON element, for validation.</summary>
    internal static JsonElement ToElement(object? value)
    {
        try
        {
            return JsonSerializer.SerializeToElement(value, Options);
        }
        catch (System.Exception e) when (e is JsonException or System.NotSupportedException)
        {
            throw new TassiException("Request body could not be encoded as JSON: " + e.Message, e);
        }
    }

    internal static string Serialize(object? value)
    {
        try
        {
            return JsonSerializer.Serialize(value, Options);
        }
        catch (System.Exception e) when (e is JsonException or System.NotSupportedException)
        {
            throw new TassiException("Request body could not be encoded as JSON: " + e.Message, e);
        }
    }
}
