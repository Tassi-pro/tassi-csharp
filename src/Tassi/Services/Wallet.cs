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
    /// Gets the wallet. The API returns the amounts as JSON numbers: they come back as strings ("988.65").
    /// </summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{wallet: {balance, held_amount, available_balance, currency, last_move_date}}</c>.</returns>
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

    /// <summary>Lists the wallet movements.</summary>
    /// <param name="type">Only this movement type: see <see cref="WalletMovementType"/>.</param>
    /// <param name="page">Page number.</param>
    /// <param name="perPage">Page size.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>{wallet_movements: [...], meta: {...}}</c>.</returns>
    /// <exception cref="InvalidParametersException">The type is neither "credit" nor "debit".</exception>
    public Task<JsonObject> HistoryAsync(
        string? type = null,
        int? page = null,
        int? perPage = null,
        CancellationToken cancellationToken = default)
    {
        if (type is not null && !System.Linq.Enumerable.Contains(WalletMovementType.All, type))
        {
            throw new InvalidParametersException("type must be \"credit\" or \"debit\".");
        }

        return Transport.SendAsync(
            "GET",
            "/marketplace_module/wallet/history",
            Query(("type", type), ("page", page), ("per_page", perPage)),
            cancellationToken: cancellationToken);
    }
}
