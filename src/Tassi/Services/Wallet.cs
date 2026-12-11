using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Your Tassi wallet.</summary>
public sealed class Wallet : AbstractService
{
    private static readonly string[] AmountFields = { "balance", "held_amount", "available_balance" };

    internal Wallet(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>
    /// Gets the wallet: <c>{wallet: {balance, held_amount, available_balance, currency, last_move_date}}</c>.
    /// The API returns the amounts as JSON numbers: they come back as strings ("988.65").
    /// </summary>
    public async Task<JsonObject> GetAsync(CancellationToken cancellationToken = default)
    {
        var data = await Transport.SendAsync("GET", "/marketplace_module/wallet", cancellationToken: cancellationToken).ConfigureAwait(false);

        if (data["wallet"] is JsonObject wallet)
        {
            foreach (var field in AmountFields)
            {
                if (wallet.ContainsKey(field))
                {
                    var normalized = Amount.Normalize(wallet[field]);
                    wallet[field] = normalized is null ? null : JsonValue.Create(normalized);
                }
            }
        }

        return data;
    }

    /// <summary>Lists the wallet movements, optionally of one <see cref="WalletMovementType"/>: <c>{wallet_movements, meta}</c>.</summary>
    /// <exception cref="InvalidParametersException">The type is neither "credit" nor "debit".</exception>
    public Task<JsonObject> HistoryAsync(
        string? type = null,
        int? page = null,
        int? perPage = null,
        CancellationToken cancellationToken = default)
    {
        if (type is not null && !WalletMovementType.All.Contains(type))
        {
            throw new InvalidParametersException("type must be \"credit\" or \"debit\".");
        }

        return Transport.SendAsync(
            "GET",
            "/marketplace_module/wallet/history",
            new Dictionary<string, object?> { ["type"] = type, ["page"] = page, ["per_page"] = perPage },
            cancellationToken: cancellationToken);
    }
}
