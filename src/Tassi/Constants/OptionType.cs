using System.Collections.Generic;

namespace Tassi;

/// <summary>Delivery option types, as in <c>option_type</c> of rates and delivery options.</summary>
public static class OptionType
{
    /// <summary>Express delivery.</summary>
    public const string Express = "express";

    /// <summary>Standard delivery.</summary>
    public const string Standard = "standard";

    /// <summary>Economy delivery.</summary>
    public const string Economy = "economy";

    /// <summary>Every option type.</summary>
    public static readonly IReadOnlyList<string> All = new[] { Express, Standard, Economy };
}
