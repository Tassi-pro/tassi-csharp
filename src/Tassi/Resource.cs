using Newtonsoft.Json.Linq;
using Tassi.Exceptions;

namespace Tassi;

/// <summary>
/// Classe de base pour toutes les ressources API
/// </summary>
public abstract class Resource : TassiObject
{
    private static Requestor? _requestor;

    protected Resource() : base() { }

    protected Resource(object? id) : base(id) { }

    public static void SetRequestor(Requestor requestor)
    {
        _requestor = requestor;
    }

    protected static Requestor GetRequestor()
    {
        return _requestor ??= new Requestor();
    }

    protected static string ClassName<T>() where T : Resource
    {
        return typeof(T).Name.ToLower();
    }

    protected static string ClassPath<T>() where T : Resource
    {
        var name = ClassName<T>();
        return $"/{Util.Pluralize(name)}";
    }

    protected static string ResourcePath<T>(object id) where T : Resource
    {
        if (id == null)
        {
            var klass = ClassName<T>();
            throw new InvalidRequestException(
                $"Could not determine which URL to request: {klass} instance has invalid ID: null");
        }

        return $"{ClassPath<T>()}/{id}";
    }

    public string InstanceUrl()
    {
        if (Id == null)
        {
            throw new InvalidRequestException(
                $"Could not determine which URL to request: {GetType().Name} instance has invalid ID: null");
        }

        var name = GetType().Name.ToLower();
        return $"/{Util.Pluralize(name)}/{Id}";
    }

    protected static async Task<TassiResponse> StaticRequestAsync(
        HttpMethod method,
        string url,
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        return await GetRequestor().RequestAsync(method, url, parameters, headers);
    }

    protected static async Task<TassiObject> RetrieveAsync<T>(
        object id,
        Dictionary<string, string>? headers = null) where T : Resource
    {
        var url = ResourcePath<T>(id);
        var className = ClassName<T>();

        var response = await StaticRequestAsync(HttpMethod.Get, url, null, headers);
        var data = response.Data;

        // Si la réponse contient la clé du nom de classe, l'utiliser
        var objData = data[className] as JObject ?? data;

        return Util.ToTassiObject(objData);
    }

    protected static async Task<TassiObject> AllAsync<T>(
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null) where T : Resource
    {
        var path = ClassPath<T>();
        var response = await StaticRequestAsync(HttpMethod.Get, path, parameters, headers);
        return Util.ToTassiObject(response.Data);
    }

    protected static async Task<TassiObject> CreateAsync<T>(
        Dictionary<string, object> parameters,
        Dictionary<string, string>? headers = null) where T : Resource
    {
        var url = ClassPath<T>();
        var className = ClassName<T>();

        var response = await StaticRequestAsync(HttpMethod.Post, url, parameters, headers);
        var data = response.Data;

        var objData = data[className] as JObject ?? data;

        return Util.ToTassiObject(objData);
    }

    protected static async Task<TassiObject> UpdateAsync<T>(
        object id,
        Dictionary<string, object> parameters,
        Dictionary<string, string>? headers = null) where T : Resource
    {
        var url = ResourcePath<T>(id);
        var className = ClassName<T>();

        var response = await StaticRequestAsync(HttpMethod.Put, url, parameters, headers);
        var data = response.Data;

        var objData = data[className] as JObject ?? data;

        return Util.ToTassiObject(objData);
    }

    protected async Task<TassiObject> DeleteAsync(
        Dictionary<string, string>? headers = null)
    {
        var url = InstanceUrl();
        await StaticRequestAsync(HttpMethod.Delete, url, null, headers);
        return this;
    }
}