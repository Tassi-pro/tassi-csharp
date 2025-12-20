namespace Tassi;

/// <summary>
/// Gestion des marketplaces
/// </summary>
public class Marketplace : Resource
{
    public Marketplace() : base() { }

    public Marketplace(object? id) : base(id) { }

    /// <summary>
    /// Récupère une marketplace par ID
    /// </summary>
    public static async Task<TassiObject> RetrieveAsync(
        object id,
        Dictionary<string, string>? headers = null)
    {
        return await RetrieveAsync<Marketplace>(id, headers);
    }

    /// <summary>
    /// Met à jour une marketplace
    /// </summary>
    public static async Task<TassiObject> UpdateAsync(
        object id,
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        return await UpdateAsync<Marketplace>(id, parameters ?? new Dictionary<string, object>(), headers);
    }

    /// <summary>
    /// Récupère l'historique du portefeuille
    /// </summary>
    public async Task<TassiObject> GetWalletHistoryAsync(
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        var url = $"{InstanceUrl()}/wallet_history";
        var response = await StaticRequestAsync(HttpMethod.Get, url, parameters, headers);
        return Util.ToTassiObject(response.Data);
    }
}