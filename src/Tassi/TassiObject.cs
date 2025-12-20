using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Tassi;

/// <summary>
/// Classe de base pour tous les objets Tassi
/// </summary>
public class TassiObject
{
    [JsonProperty("id")]
    public object? Id { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JToken>? AdditionalData { get; set; }

    public TassiObject()
    {
        AdditionalData = new Dictionary<string, JToken>();
    }

    public TassiObject(object? id) : this()
    {
        Id = id;
    }

    /// <summary>
    /// Accès dynamique aux propriétés
    /// </summary>
    public JToken? this[string key]
    {
        get => AdditionalData?.GetValueOrDefault(key);
        set
        {
            AdditionalData ??= new Dictionary<string, JToken>();
            AdditionalData[key] = value!;
        }
    }

    /// <summary>
    /// Obtenir une valeur typée
    /// </summary>
    public T? GetValue<T>(string key)
    {
        if (AdditionalData == null || !AdditionalData.ContainsKey(key))
            return default;

        return AdditionalData[key].ToObject<T>();
    }

    public override string ToString()
    {
        var idStr = Id != null ? $" id={Id}" : "";
        return $"<{GetType().Name}{idStr}>";
    }
}