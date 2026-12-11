using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Pickup points: the places where Tassi collects your parcels.</summary>
public sealed class PickupPoints : AbstractService
{
    private const string Path = "/marketplace_module/pickup_points";

    internal PickupPoints(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>Lists the pickup points.</summary>
    /// <param name="page">Page number.</param>
    /// <param name="serviceableOnly">Only the points a carrier currently serves.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{pickup_points: [...], meta: {...}}</c>.</returns>
    public Task<JsonObject> ListAsync(int? page = null, bool serviceableOnly = false, CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "GET",
            Path,
            Query(("page", page), ("serviceable", serviceableOnly ? "1" : null)),
            cancellationToken: cancellationToken);

    /// <summary>Gets a pickup point.</summary>
    /// <param name="id">The pickup point id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{pickup_point: {...}}</c>.</returns>
    public Task<JsonObject> GetAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"{Path}/{Id(id)}", cancellationToken: cancellationToken);

    /// <summary>Creates a pickup point.</summary>
    /// <param name="pickupPoint">The fields; name, address, city and country_id are required. Give latitude and longitude.</param>
    /// <param name="options">Idempotency key; a random one is generated when absent.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{pickup_point: {...}}</c>.</returns>
    public Task<JsonObject> CreateAsync(object pickupPoint, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "POST",
            Path,
            body: new Dictionary<string, object?> { ["pickup_point"] = pickupPoint },
            idempotencyKey: Key(options),
            cancellationToken: cancellationToken);

    /// <summary>Updates a pickup point.</summary>
    /// <param name="id">The pickup point id.</param>
    /// <param name="pickupPoint">The fields to change.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{pickup_point: {...}}</c>.</returns>
    public Task<JsonObject> UpdateAsync(long id, object pickupPoint, CancellationToken cancellationToken = default) =>
        // A PUT sets the same value again: replaying it is safe.
        Transport.SendAsync(
            "PUT",
            $"{Path}/{Id(id)}",
            body: new Dictionary<string, object?> { ["pickup_point"] = pickupPoint },
            retryable: true,
            cancellationToken: cancellationToken);

    /// <summary>Deletes a pickup point.</summary>
    /// <param name="id">The pickup point id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The API answer.</returns>
    public Task<JsonObject> DeleteAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("DELETE", $"{Path}/{Id(id)}", retryable: true, cancellationToken: cancellationToken);
}
