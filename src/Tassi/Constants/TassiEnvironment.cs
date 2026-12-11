namespace Tassi;

/// <summary>The Tassi API environment.</summary>
public enum TassiEnvironment
{
    /// <summary>Test environment, with no real money or shipments (default).</summary>
    Sandbox = 0,

    /// <summary>Live environment.</summary>
    Production = 1,
}
