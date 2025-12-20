using Newtonsoft.Json.Linq;

namespace Tassi;

/// <summary>
/// Fonctions utilitaires
/// </summary>
public static class Util
{
    /// <summary>
    /// Convertit un JObject en TassiObject
    /// </summary>
    public static TassiObject ToTassiObject(JObject data)
    {
        var obj = new TassiObject();

        foreach (var property in data.Properties())
        {
            if (property.Name == "id")
            {
                obj.Id = property.Value.ToObject<object>();
            }
            else
            {
                obj[property.Name] = property.Value;
            }
        }

        return obj;
    }

    /// <summary>
    /// Convertit un JArray en liste de TassiObject
    /// </summary>
    public static List<TassiObject> ToTassiObjectList(JArray data)
    {
        return data.Select(item => ToTassiObject((JObject)item)).ToList();
    }

    /// <summary>
    /// Pluralise un nom de classe
    /// </summary>
    public static string Pluralize(string word)
    {
        if (string.IsNullOrEmpty(word))
            return word;

        if (word.EndsWith("y"))
            return word[..^1] + "ies";

        if (word.EndsWith("s"))
            return word + "es";

        return word + "s";
    }
}