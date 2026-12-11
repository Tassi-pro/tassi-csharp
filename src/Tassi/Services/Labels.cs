using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>
/// Shipping labels. The <c>download_url</c> requires no key and expires after 2 hours:
/// fetch it again when you need to display it, do not store it.
/// </summary>
public sealed class Labels : AbstractService
{
    internal Labels(HttpTransport transport)
        : base(transport)
    {
    }

    /// <summary>Lists the labels of a package, most recent first: <c>{shipping_labels}</c>.</summary>
    public Task<JsonObject> ListAsync(long packageId, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"/packages/{Id(packageId)}/shipping_labels", cancellationToken: cancellationToken);

    /// <summary>Gets one label of a package: <c>{shipping_label}</c>.</summary>
    public Task<JsonObject> GetAsync(long packageId, long labelId, CancellationToken cancellationToken = default) =>
        Transport.SendAsync("GET", $"/packages/{Id(packageId)}/shipping_labels/{Id(labelId)}", cancellationToken: cancellationToken);

    /// <summary>Gets the most recent label ready to print, or null when none can be.</summary>
    public async Task<JsonObject?> LatestAsync(long packageId, CancellationToken cancellationToken = default)
    {
        var response = await ListAsync(packageId, cancellationToken).ConfigureAwait(false);
        if (response["shipping_labels"] is not JsonArray labels)
        {
            return null;
        }

        foreach (var node in labels)
        {
            if (node is JsonObject label && LabelStatus.Printable.Contains(Params.Text(label["status"]) ?? string.Empty))
            {
                return label;
            }
        }

        return null;
    }
}
