using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Tassi.Exceptions;

namespace Tassi;

/// <summary>
/// Gestionnaire des requêtes HTTP vers l'API Tassi
/// </summary>
public class Requestor
{
    private const string SANDBOX_BASE = "https://tassi-api.exanora.com";
    private const string LIVE_BASE = "https://tassi-api.exanora.com";

    private readonly HttpClient _client;

    public Requestor()
    {
        var handler = new HttpClientHandler();

        if (!TassiConfiguration.VerifySslCerts)
        {
            handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        }

        _client = new HttpClient(handler);
    }

    public Requestor(HttpClient client)
    {
        _client = client;
    }

    public async Task<TassiResponse> RequestAsync(
        HttpMethod method,
        string path,
        Dictionary<string, object>? parameters = null,
        Dictionary<string, string>? headers = null)
    {
        var url = BuildUrl(path);
        var request = new HttpRequestMessage(method, url);

        // Ajouter les headers par défaut
        foreach (var header in GetDefaultHeaders())
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        // Ajouter les headers personnalisés
        if (headers != null)
        {
            foreach (var header in headers)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        // Ajouter les paramètres
        if (parameters != null && parameters.Count > 0)
        {
            if (method == HttpMethod.Get || method == HttpMethod.Delete)
            {
                var queryString = string.Join("&",
                    parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value?.ToString() ?? "")}"));
                request.RequestUri = new Uri($"{url}?{queryString}");
            }
            else
            {
                var json = JsonConvert.SerializeObject(parameters);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }
        }

        try
        {
            var response = await _client.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                HandleErrorResponse(response, content, request);
            }

            var data = string.IsNullOrEmpty(content)
                ? new JObject()
                : JObject.Parse(content);

            return new TassiResponse(data, new Dictionary<string, object>
            {
                { "environment", TassiConfiguration.Environment }
            });
        }
        catch (HttpRequestException ex)
        {
            throw new ApiConnectionException($"Request error: {ex.Message}", ex);
        }
    }

    private string GetBaseUrl()
    {
        if (!string.IsNullOrEmpty(TassiConfiguration.ApiBase))
            return TassiConfiguration.ApiBase;

        return TassiConfiguration.Environment == "live" ? LIVE_BASE : SANDBOX_BASE;
    }

    private string BuildUrl(string path)
    {
        return $"{GetBaseUrl()}{path}";
    }

    private Dictionary<string, string> GetDefaultHeaders()
    {
        return new Dictionary<string, string>
        {
            { "X-Version", TassiConfiguration.VERSION },
            { "X-Source", "Tassi CSharpLib" },
            { "Authorization", $"Bearer {TassiConfiguration.ApiKey}" },
            { "Content-Type", "application/json" },
            { "Accept", "application/json" }
        };
    }

    private void HandleErrorResponse(
        HttpResponseMessage response,
        string content,
        HttpRequestMessage request)
    {
        var message = $"API Error ({(int)response.StatusCode}): {content}";

        throw new ApiConnectionException(
            message,
            response.StatusCode,
            request,
            response);
    }
}