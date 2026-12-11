using System.Collections.Generic;

namespace Tassi;

/// <summary>Wallet movement types, for <c>Wallet.HistoryAsync</c>.</summary>
public static class WalletMovementType
{
    /// <summary>Money added to the wallet.</summary>
    public const string Credit = "credit";

    /// <summary>Money taken from the wallet.</summary>
    public const string Debit = "debit";

    /// <summary>Every movement type.</summary>
    public static readonly IReadOnlyList<string> All = new[] { Credit, Debit };
}
