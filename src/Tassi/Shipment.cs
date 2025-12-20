namespace Tassi;

/// <summary>
/// Gestion des expéditions
/// </summary>
public class Shipment : Resource
{
    public Shipment() : base() { }

    public Shipment(object? id) : base(id) { }

    /// <summary>
    /// Crée une expédition et retourne les options de livraison
    /// </summary>
    public static async Task<TassiObject> CreateAsync(
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        var url = ClassPath<Shipment>();
        var response = await StaticRequestAsync(
            HttpMethod.Post,
            url,
            parameters ?? new Dictionary<string, object>(),
            headers);

        return Util.ToTassiObject(response.Data);
    }

    /// <summary>
    /// Confirme une expédition avec la route choisie
    /// </summary>
    public static async Task<TassiObject> ConfirmAsync(
        object routeId,
        Dictionary<string, string>? headers = null)
    {
        var url = $"{ClassPath<Shipment>()}/confirm";
        var parameters = new Dictionary<string, object>
        {
            { "route_id", routeId }
        };

        var response = await StaticRequestAsync(HttpMethod.Post, url, parameters, headers);
        return Util.ToTassiObject(response.Data);
    }
}