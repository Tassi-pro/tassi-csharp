using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Tassi;

/// <summary>Options of <see cref="TassiClient"/>.</summary>
public sealed class TassiClientOptions
{
    /// <summary><see cref="TassiEnvironment.Sandbox"/> (default) or <see cref="TassiEnvironment.Production"/>.</summary>
    public TassiEnvironment Environment { get; set; } = TassiEnvironment.Sandbox;

    /// <summary>Timeout per request attempt (10 s by default).</summary>
    public TimeSpan Timeout { get; set; } = TassiClient.DefaultTimeout;

    /// <summary>Retries on network errors, 429 and 5xx (2 by default). Writes are retried only with an idempotency key.</summary>
    public int MaxRetries { get; set; } = TassiClient.DefaultMaxRetries;

    /// <summary>Appended to the User-Agent, e.g. "my-plugin/1.2.0".</summary>
    public string? UserAgentSuffix { get; set; }

    /// <summary>Your own <see cref="System.Net.Http.HttpClient"/> (dependency injection, proxy). It is not disposed by the client.</summary>
    public HttpClient? HttpClient { get; set; }

    /// <summary>A message handler for the client's own <see cref="System.Net.Http.HttpClient"/> (tests, proxy). Ignored when <see cref="HttpClient"/> is set.</summary>
    public HttpMessageHandler? HttpMessageHandler { get; set; }

    /// <summary>Overrides the API URL (Tassi staging, tests).</summary>
    internal string? BaseUrl { get; set; }

    /// <summary>Replaces the wait between two attempts (tests).</summary>
    internal Func<TimeSpan, CancellationToken, Task>? Sleeper { get; set; }
}
