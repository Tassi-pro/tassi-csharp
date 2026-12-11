namespace Tassi;

/// <summary>Webhook endpoint statuses.</summary>
public static class WebhookEndpointStatus
{
    /// <summary>The endpoint receives events.</summary>
    public const string Enabled = "enabled";

    /// <summary>The endpoint is disabled, e.g. after 3 days of failures.</summary>
    public const string Disabled = "disabled";
}
