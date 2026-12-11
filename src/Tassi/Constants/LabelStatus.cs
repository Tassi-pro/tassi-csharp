using System.Collections.Generic;

namespace Tassi;

/// <summary>Shipping label statuses.</summary>
public static class LabelStatus
{
    /// <summary>The label was generated.</summary>
    public const string Generated = "generated";

    /// <summary>The label was printed.</summary>
    public const string Printed = "printed";

    /// <summary>The label could not be generated.</summary>
    public const string Failed = "failed";

    /// <summary>The label expired.</summary>
    public const string Expired = "expired";

    /// <summary>Statuses of a label that can be printed.</summary>
    public static readonly IReadOnlyList<string> Printable = new[] { Generated, Printed };
}
