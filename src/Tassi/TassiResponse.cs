using Newtonsoft.Json.Linq;

namespace Tassi;

/// <summary>
/// Représente une réponse de l'API Tassi
/// </summary>
public class TassiResponse
{
    public JObject Data { get; set; }
    public Dictionary<string, object> Options { get; set; }

    public TassiResponse(JObject data, Dictionary<string, object> options)
    {
        Data = data;
        Options = options;
    }
}