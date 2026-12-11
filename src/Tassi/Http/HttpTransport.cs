using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Tassi.Exceptions;

namespace Tassi.Http;

/// <summary>Sends requests to the Tassi API: authentication, timeouts, retries with backoff and error mapping.</summary>
internal sealed class HttpTransport
{
    /// <summary>Backoff between retries: 0.5 s, 1 s, 2 s... capped at 8 s, 20 % jitter either way.</summary>
    private const double BackoffBaseSeconds = 0.5;
    private const double BackoffMaxSeconds = 8.0;
    private const double BackoffJitter = 0.2;

    /// <summary>Upper bound for any wait, including a server-sent Retry-After.</summary>
    private const double MaxWaitSeconds = 30.0;

    private static readonly int[] RetryableStatuses = { 429, 500, 502, 503, 504 };
    private static readonly Random JitterSource = new();

    private readonly HttpClient httpClient;
    private readonly string apiKey;
    private readonly string baseUrl;
    private readonly string userAgent;
    private readonly TimeSpan timeout;
    private readonly int maxRetries;
    private readonly Func<TimeSpan, CancellationToken, Task> sleeper;

    internal HttpTransport(
        HttpClient httpClient,
        string apiKey,
        string baseUrl,
        string userAgent,
        TimeSpan timeout,
        int maxRetries,
        Func<TimeSpan, CancellationToken, Task>? sleeper)
    {
        this.httpClient = httpClient;
        this.apiKey = apiKey;
        this.baseUrl = baseUrl;
        this.userAgent = userAgent;
        this.timeout = timeout;
        this.maxRetries = maxRetries;
        this.sleeper = sleeper ?? ((delay, token) => Task.Delay(delay, token));
    }

    /// <summary>Calls the API and returns the JSON object it answers.</summary>
    /// <param name="method">HTTP method, upper case.</param>
    /// <param name="path">Path starting with "/".</param>
    /// <param name="query">Query parameters; null values are skipped.</param>
    /// <param name="body">Body, serialized as JSON.</param>
    /// <param name="idempotencyKey">Idempotency-Key header.</param>
    /// <param name="authenticated">False for the public endpoints (tracking).</param>
    /// <param name="retryable">True if the call can be safely replayed. Default: GET, or a write with an Idempotency-Key.</param>
    /// <param name="cancellationToken">Cancels the call and any wait.</param>
    internal async Task<JsonObject> SendAsync(
        string method,
        string path,
        IEnumerable<KeyValuePair<string, object?>>? query = null,
        object? body = null,
        string? idempotencyKey = null,
        bool authenticated = true,
        bool? retryable = null,
        CancellationToken cancellationToken = default)
    {
        var canReplay = retryable ?? (method == "GET" || idempotencyKey is not null);
        var url = baseUrl + path + BuildQuery(query);
        var json = body is null ? null : Json.Serialize(body);

        for (var attempt = 1; ; attempt++)
        {
            var canRetry = canReplay && attempt <= maxRetries;

            HttpResponseMessage response;
            string text;
            try
            {
                using var request = BuildRequest(method, url, json, idempotencyKey, authenticated);
                using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutSource.CancelAfter(timeout);

                try
                {
                    response = await httpClient
                        .SendAsync(request, HttpCompletionOption.ResponseContentRead, timeoutSource.Token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException($"Timed out after {timeout.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)} s.");
                }

                using (response)
                {
                    text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var status = (int)response.StatusCode;

                    if (status is >= 200 and < 300)
                    {
                        return Decode(text);
                    }

                    // A retried DELETE that answers 404 means an earlier attempt already deleted the
                    // resource and only its response was lost.
                    if (status == 404 && method == "DELETE" && attempt > 1)
                    {
                        return new JsonObject();
                    }

                    // 409 = same Idempotency-Key still in progress: worth waiting for, but only then.
                    var retryableStatus = Array.IndexOf(RetryableStatuses, status) >= 0
                        || (status == 409 && idempotencyKey is not null);
                    if (!canRetry || !retryableStatus)
                    {
                        throw ApiException.FromResponse(status, text, idempotencyKey is not null);
                    }

                    await WaitAsync(attempt, RetryAfter(response), cancellationToken).ConfigureAwait(false);
                    continue;
                }
            }
            catch (Exception e) when (e is HttpRequestException or TimeoutException)
            {
                // Only transport failures (timeout, DNS, connection reset) are worth retrying.
                if (!canRetry)
                {
                    throw new NetworkException("Could not reach the Tassi API: " + e.Message, e);
                }

                await WaitAsync(attempt, null, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static string BuildQuery(IEnumerable<KeyValuePair<string, object?>>? query)
    {
        var pairs = (query ?? Enumerable.Empty<KeyValuePair<string, object?>>())
            .Where(pair => pair.Value is not null)
            .Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(QueryValue(pair.Value!)))
            .ToList();

        return pairs.Count == 0 ? string.Empty : "?" + string.Join("&", pairs);
    }

    private static string QueryValue(object value) => value switch
    {
        bool flag => flag ? "true" : "false",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    private static JsonObject Decode(string raw)
    {
        if (raw.Trim().Length == 0)
        {
            return new JsonObject();
        }

        JsonNode? data;
        try
        {
            data = JsonNode.Parse(raw);
        }
        catch (Exception e) when (e is JsonException or ArgumentException)
        {
            throw new TassiException("Unreadable API response (invalid JSON): " + e.Message, e);
        }

        return data as JsonObject ?? new JsonObject { ["value"] = data };
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Retry-After", out var values))
        {
            return null;
        }

        var raw = values.FirstOrDefault()?.Trim();

        return raw is { Length: > 0 } && raw.All(c => c is >= '0' and <= '9') && double.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            ? TimeSpan.FromSeconds(seconds)
            : null;
    }

    private HttpRequestMessage BuildRequest(string method, string url, string? json, string? idempotencyKey, bool authenticated)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        request.Headers.TryAddWithoutValidation("User-Agent", userAgent);

        if (authenticated)
        {
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
        }

        if (idempotencyKey is not null)
        {
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return request;
    }

    private Task WaitAsync(int attempt, TimeSpan? retryAfter, CancellationToken cancellationToken)
    {
        var delay = retryAfter ?? ExponentialBackoffWithJitter(attempt);

        return sleeper(TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds, MaxWaitSeconds)), cancellationToken);
    }

    private static TimeSpan ExponentialBackoffWithJitter(int attempt)
    {
        var backoff = Math.Min(BackoffMaxSeconds, BackoffBaseSeconds * Math.Pow(2, attempt - 1));
        double random;
        lock (JitterSource)
        {
            random = JitterSource.NextDouble();
        }

        return TimeSpan.FromSeconds(backoff * (1 - BackoffJitter + (random * 2 * BackoffJitter)));
    }
}
