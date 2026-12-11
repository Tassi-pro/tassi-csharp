using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;
using Tassi.Http;
using Tassi.Services;

namespace Tassi;

/// <summary>
/// Entry point. One client per Tassi account, no global state. Server-side only: it needs your secret key.
/// </summary>
public sealed class TassiClient : IDisposable
{
    /// <summary>Only secret keys can call the API.</summary>
    public const string SecretKeyPrefix = "tassi_sec_";

    /// <summary>Default timeout per request attempt: 10 seconds.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Default number of retries: 2.</summary>
    public const int DefaultMaxRetries = 2;

    private const string SandboxUrl = "https://sandbox-api.tassi.pro";
    private const string ProductionUrl = "https://api.tassi.pro";

    private readonly HttpTransport transport;
    private readonly HttpClient? ownedHttpClient;

    /// <summary>Creates a client.</summary>
    /// <param name="apiKey">Your secret key (<c>tassi_sec_...</c>). Read it from the environment.</param>
    /// <param name="options">Environment, timeout, retries and so on. All optional.</param>
    /// <exception cref="InvalidParametersException">The key is not a secret key, or an option is invalid.</exception>
    public TassiClient(string apiKey, TassiClientOptions? options = null)
    {
        options ??= new TassiClientOptions();
        var key = (apiKey ?? string.Empty).Trim();
        // No inner space or line break: it would end up, in clear, in a header error.
        if (!Regex.IsMatch(key, "^tassi_sec_[A-Za-z0-9_-]+$"))
        {
            // The key is never echoed: it may be a pasted secret.
            throw new InvalidParametersException("Invalid API key: only a \"tassi_sec_…\" secret key is accepted.");
        }

        var defaultUrl = options.Environment switch
        {
            TassiEnvironment.Sandbox => SandboxUrl,
            TassiEnvironment.Production => ProductionUrl,
            _ => throw new InvalidParametersException("environment must be \"sandbox\" or \"production\"."),
        };

        var baseUrl = (options.BaseUrl ?? defaultUrl).TrimEnd('/');
        if (!baseUrl.StartsWith("https://", StringComparison.Ordinal))
        {
            throw new InvalidParametersException("The base URL must be an https URL.");
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            throw new InvalidParametersException("timeout must be positive.");
        }

        if (options.MaxRetries < 0)
        {
            throw new InvalidParametersException("maxRetries cannot be negative.");
        }

        var userAgent = $"tassi-csharp/{Version} .NET/{Environment.Version.Major}.{Environment.Version.Minor}";
        if (!string.IsNullOrEmpty(options.UserAgentSuffix))
        {
            userAgent += " " + options.UserAgentSuffix;
        }

        var httpClient = options.HttpClient;
        if (httpClient is null)
        {
            // The timeout is applied per attempt by the transport.
            ownedHttpClient = options.HttpMessageHandler is null
                ? new HttpClient()
                : new HttpClient(options.HttpMessageHandler, disposeHandler: false);
            ownedHttpClient.Timeout = Timeout.InfiniteTimeSpan;
            httpClient = ownedHttpClient;
        }

        transport = new HttpTransport(httpClient, key, baseUrl, userAgent, options.Timeout, options.MaxRetries, options.Sleeper);

        Rates = new Rates(transport);
        Shipments = new Shipments(transport);
        Labels = new Labels(transport);
        Tracking = new Tracking(transport);
        PickupPoints = new PickupPoints(transport);
        WebhookEndpoints = new WebhookEndpoints(transport);
        Wallet = new Wallet(transport);
    }

    /// <summary>The library version, from the package.</summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>Shipping rates.</summary>
    public Rates Rates { get; }

    /// <summary>Shipments.</summary>
    public Shipments Shipments { get; }

    /// <summary>Shipping labels.</summary>
    public Labels Labels { get; }

    /// <summary>Public tracking.</summary>
    public Tracking Tracking { get; }

    /// <summary>Pickup points.</summary>
    public PickupPoints PickupPoints { get; }

    /// <summary>Webhook endpoints.</summary>
    public WebhookEndpoints WebhookEndpoints { get; }

    /// <summary>Your wallet.</summary>
    public Wallet Wallet { get; }

    /// <summary>Direct call to an operation the library does not expose yet; returns the JSON object the API answers.</summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">API path, e.g. "/countries".</param>
    /// <param name="query">Query parameters; null values are skipped.</param>
    /// <param name="body">Body, serialized as JSON.</param>
    /// <param name="options">An idempotency key, if the call creates something. Without one, only a GET is retried.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public Task<JsonObject> RequestAsync(
        string method,
        string path,
        IDictionary<string, object?>? query = null,
        object? body = null,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default) =>
        transport.SendAsync(
            method.ToUpperInvariant(),
            "/" + path.TrimStart('/'),
            query,
            body,
            options?.IdempotencyKey is { } key ? IdempotencyKey.Check(key) : null,
            cancellationToken: cancellationToken);

    /// <summary>Disposes the internal <see cref="HttpClient"/>. A client you passed in is left alone.</summary>
    public void Dispose() => ownedHttpClient?.Dispose();

    private static string ReadVersion()
    {
        var informational = typeof(TassiClient).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrEmpty(informational))
        {
            return "0.0.0";
        }

        // The SDK may append "+<commit>" to the informational version.
        var plus = informational!.IndexOf('+');

        return plus == -1 ? informational : informational.Substring(0, plus);
    }
}
