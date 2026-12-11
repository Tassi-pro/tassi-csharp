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

    /// <summary>Lists the pickup points, optionally only those a carrier currently serves: <c>{pickup_points, meta}</c>.</summary>
    public Task<JsonObject> ListAsync(int? page = null, bool serviceableOnly = false, CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "GET",
            Path,
            new Dictionary<string, object?> { ["page"] = page, ["serviceable"] = serviceableOnly ? "1" : null },
            cancellationToken: cancellationToken);

    /// <summary>Gets a pickup point: <c>{pickup_point}</c>.</summary>
    public Task<JsonObject> GetAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"{Path}/{Id(id)}", cancellationToken: cancellationToken);

    /// <summary>Creates a pickup point (name, address, city and country_id are required; give latitude and longitude): <c>{pickup_point}</c>.</summary>
    public Task<JsonObject> CreateAsync(object pickupPoint, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        Transport.SendAsync(
            "POST",
            Path,
            body: new Dictionary<string, object?> { ["pickup_point"] = pickupPoint },
            idempotencyKey: Key(options),
            cancellationToken: cancellationToken);

    /// <summary>Updates a pickup point with the fields to change: <c>{pickup_point}</c>.</summary>
    public Task<JsonObject> UpdateAsync(long id, object pickupPoint, CancellationToken cancellationToken = default) =>
        // A PUT sets the same value again: replaying it is safe.
        Transport.SendAsync(
            "PUT",
            $"{Path}/{Id(id)}",
            body: new Dictionary<string, object?> { ["pickup_point"] = pickupPoint },
            retryable: true,
            cancellationToken: cancellationToken);

    /// <summary>Deletes a pickup point.</summary>
    public Task<JsonObject> DeleteAsync(long id, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("DELETE", $"{Path}/{Id(id)}", retryable: true, cancellationToken: cancellationToken);
}
