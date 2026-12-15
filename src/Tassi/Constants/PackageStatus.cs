using System.Collections.Generic;

namespace Tassi;

/// <summary>Package statuses, as sent in <c>status</c> and in <c>package.*</c> webhook events.</summary>
public static class PackageStatus
{
    /// <summary>The package was created.</summary>
    public const string Created = "created";

    /// <summary>Waiting for the carrier to confirm.</summary>
    public const string PendingCarrierConfirmation = "pending_carrier_confirmation";

    /// <summary>Confirmed.</summary>
    public const string Confirmed = "confirmed";

    /// <summary>The label was printed.</summary>
    public const string LabelPrinted = "label_printed";

    /// <summary>Waiting to be picked up.</summary>
    public const string AwaitingPickup = "awaiting_pickup";

    /// <summary>Picked up by the carrier.</summary>
    public const string PickedUp = "picked_up";

    /// <summary>On its way.</summary>
    public const string InTransit = "in_transit";

    /// <summary>Out for delivery.</summary>
    public const string OutForDelivery = "out_for_delivery";

    /// <summary>A delivery attempt failed.</summary>
    public const string DeliveryAttempted = "delivery_attempted";

    /// <summary>Kept after the last failed attempt, before going back to the sender.</summary>
    public const string OnHold = "on_hold";

    /// <summary>Stopped at customs, waiting for an action.</summary>
    public const string CustomsHold = "customs_hold";

    /// <summary>On its way back to the sender.</summary>
    public const string Returning = "returning";

    /// <summary>Delivered.</summary>
    public const string Delivered = "delivered";

    /// <summary>Delivery confirmed by the recipient.</summary>
    public const string ConfirmDelivered = "confirm_delivered";

    /// <summary>An exception occurred.</summary>
    public const string Exception = "exception";

    /// <summary>Cancelled.</summary>
    public const string Cancelled = "cancelled";

    /// <summary>No carrier accepted the route.</summary>
    public const string RouteRejected = "route_rejected";

    /// <summary>Returned to the sender.</summary>
    public const string Returned = "returned";

    /// <summary>Statuses after which the package no longer changes.</summary>
    public static readonly IReadOnlyList<string> Final = new[]
    {
        Delivered, ConfirmDelivered, Cancelled, RouteRejected, Returned,
    };
}
