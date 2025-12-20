namespace Tassi;

/// <summary>
/// Gestion des packages
/// </summary>
public class Package : Resource
{
    public Package() : base() { }

    public Package(object? id) : base(id) { }

    /// <summary>
    /// Récupère un package par ID
    /// </summary>
    public static async Task<TassiObject> RetrieveAsync(
        object id,
        Dictionary<string, string>? headers = null)
    {
        return await RetrieveAsync<Package>(id, headers);
    }

    /// <summary>
    /// Liste tous les packages
    /// </summary>
    public static async Task<TassiObject> AllAsync(
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        return await AllAsync<Package>(parameters, headers);
    }

    /// <summary>
    /// Met à jour un package
    /// </summary>
    public static async Task<TassiObject> UpdateAsync(
        object id,
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        return await UpdateAsync<Package>(id, parameters ?? new Dictionary<string, object>(), headers);
    }
}