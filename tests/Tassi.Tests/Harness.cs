using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Tassi.Tests;

/// <summary>A request as the fake handler received it.</summary>
internal sealed record Call(string Method, string Url, IReadOnlyDictionary<string, string> Headers, string? Body)
{
    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;

    public JsonNode? Json() => Body is null ? null : JsonNode.Parse(Body);
}

/// <summary>Fake transport: answers with prepared responses (or throws prepared exceptions), records requests.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Queue<object> prepared;

    public FakeHandler(IEnumerable<object> prepared)
    {
        this.prepared = new Queue<object>(prepared);
    }

    public List<Call> Calls { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(header.Key == "User-Agent" ? " " : ",", header.Value);
        }

        string? body = null;
        if (request.Content is not null)
        {
            foreach (var header in request.Content.Headers)
            {
                headers[header.Key] = string.Join(",", header.Value);
            }

            body = await request.Content.ReadAsStringAsync(cancellationToken);
        }

        Calls.Add(new Call(request.Method.Method, request.RequestUri!.AbsoluteUri, headers, body));

        if (prepared.Count == 0)
        {
            throw new InvalidOperationException("No response prepared");
        }

        return prepared.Dequeue() switch
        {
            Exception error => throw error,
            Func<CancellationToken, Task<HttpResponseMessage>> custom => await custom(cancellationToken),
            HttpResponseMessage response => response,
            var other => throw new InvalidOperationException("Unexpected prepared item: " + other),
        };
    }
}

/// <summary>A client wired to a fake handler, with the waits recorded instead of slept.</summary>
internal sealed class Harness
{
    public const string ApiKey = "tassi_sec_mkp_test";

    private Harness(TassiClient client, FakeHandler handler, List<TimeSpan> sleeps)
    {
        Client = client;
        Handler = handler;
        Sleeps = sleeps;
    }

    public TassiClient Client { get; }

    public FakeHandler Handler { get; }

    public List<TimeSpan> Sleeps { get; }

    public List<Call> Calls => Handler.Calls;

    public static Harness Make(IEnumerable<object> prepared, Action<TassiClientOptions>? configure = null)
    {
        var handler = new FakeHandler(prepared);
        var sleeps = new List<TimeSpan>();
        var options = new TassiClientOptions
        {
            HttpMessageHandler = handler,
            Sleeper = (delay, _) =>
            {
                sleeps.Add(delay);

                return Task.CompletedTask;
            },
        };
        configure?.Invoke(options);

        return new Harness(new TassiClient(ApiKey, options), handler, sleeps);
    }

    public static Harness Make(params object[] prepared) => Make((IEnumerable<object>)prepared);

    public static HttpResponseMessage Json(int status, object body, IDictionary<string, string>? headers = null) =>
        Raw(status, System.Text.Json.JsonSerializer.Serialize(body), headers);

    public static HttpResponseMessage Raw(int status, string body, IDictionary<string, string>? headers = null)
    {
        var response = new HttpResponseMessage((HttpStatusCode)status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            response.Headers.Add(name, value);
        }

        return response;
    }

    public static bool JsonEquals(JsonNode? actual, string expectedJson) =>
        JsonNode.DeepEquals(actual, JsonNode.Parse(expectedJson));
}
