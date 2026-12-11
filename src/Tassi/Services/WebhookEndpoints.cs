using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Webhook endpoints: where Tassi sends your events.</summary>
public sealed class WebhookEndpoints : AbstractService
{
    private const string Path = "/webhook_endpoints";

    internal WebhookEndpoints(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>Subscribes an endpoint to every event type.</summary>
    public static IReadOnlyList<string> AllEvents { get; } = new[] { "*" };

    /// <summary>Lists the endpoints: <c>{webhook_endpoints}</c>.</summary>
    public Task<JsonObject> ListAsync(CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", Path, cancellationToken: cancellationToken);

    /// <summary>Creates an endpoint: <c>{webhook_endpoint: {..., secret}}</c>. Only this response holds the full secret.</summary>
    /// <param name="url">The https URL that receives the events.</param>
    /// <param name="enabledEvents">Event types, or <see cref="AllEvents"/> (default).</param>
    /// <param name="description">A description.</param>
    /// <param name="options">Idempotency key; a random one is generated when absent.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="InvalidParametersException">The URL does not start with https://.</exception>
    public Task<JsonObject> CreateAsync(
        string url,
        IEnumerable<string>? enabledEvents = null,
        string? description = null,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (url is null || !url.StartsWith("https://", StringComparison.Ordinal))
        {
            throw new InvalidParametersException("A webhook URL must start with https://");
        }

        var body = new Dictionary<string, object?>
        {
            ["url"] = url,
            ["enabled_events"] = (enabledEvents ?? AllEvents).ToList(),
        };
        if (description is not null)
        {
            body["description"] = description;
        }

        return Transport.SendAsync("POST", Path, body: body, idempotencyKey: Key(options), cancellationToken: cancellationToken);
    }

    /// <summary>Gets an endpoint: <c>{webhook_endpoint}</c>.</summary>
    public Task<JsonObject> GetAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"{Path}/{Id(id)}", cancellationToken: cancellationToken);

    /// <summary>Changes <c>url</c>, <c>description</c>, <c>enabled_events</c> or <c>status</c>: <c>{webhook_endpoint}</c>.</summary>
    public Task<JsonObject> UpdateAsync(long id, object changes, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("PATCH", $"{Path}/{Id(id)}", body: changes, retryable: true, cancellationToken: cancellationToken);

    /// <summary>Re-enables an endpoint disabled after 3 days of failures: <c>{webhook_endpoint}</c>.</summary>
    public Task<JsonObject> EnableAsync(long id, CancellationToken cancellationToken = default) =>
        UpdateAsync(id, new Dictionary<string, object?> { ["status"] = WebhookEndpointStatus.Enabled }, cancellationToken);

    /// <summary>Deletes an endpoint.</summary>
    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default) =>
        await Transport.SendAsync("DELETE", $"{Path}/{Id(id)}", retryable: true, cancellationToken: cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Creates a new secret, active immediately: <c>{webhook_endpoint: {..., secret}}</c>. Pass both the old and the new one to
    /// <see cref="Webhook.ConstructEvent(string, string?, IEnumerable{string}, int, long?)"/> during the switchover.
    /// </summary>
    public Task<JsonObject> RollSecretAsync(long id, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("POST", $"{Path}/{Id(id)}/roll_secret", idempotencyKey: Key(options), cancellationToken: cancellationToken);

    /// <summary>Sends a signed <c>ping</c> event right away, without retries; the answer includes your server's response.</summary>
    public Task<JsonObject> TestAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("POST", $"{Path}/{Id(id)}/test", retryable: false, cancellationToken: cancellationToken);
}
