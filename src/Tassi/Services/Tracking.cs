using System;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Public tracking by tracking number. No key is sent.</summary>
public sealed class Tracking : AbstractService
{
    internal Tracking(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>Gets the tracking of a shipment.</summary>
    /// <param name="trackingNumber">The tracking number, e.g. "TRK_D28A6BEF46281A67".</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{shipment, segments, tracking_events, progress}</c>.</returns>
    /// <exception cref="InvalidParametersException">The tracking number is empty.</exception>
    public Task<JsonObject> GetAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        var trimmed = (trackingNumber ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            throw new InvalidParametersException("The tracking number is empty.");
        }

        return Transport.SendAsync("GET", "/tracking/" + Uri.EscapeDataString(trimmed), authenticated: false, cancellationToken: cancellationToken);
    }
}
