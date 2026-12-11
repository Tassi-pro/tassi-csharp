using System.Globalization;
using Tassi.Exceptions;
using Tassi.Http;

namespace Tassi.Services;

/// <summary>Parent of the API resources. Services return the API JSON as is.</summary>
public abstract class AbstractService
{
    private protected AbstractService(HttpTransport transport)
    {
        Transport = transport;
    }

    private protected HttpTransport Transport { get; }

    private protected static string Id(long id)
    {
        if (id <= 0)
        {
            throw new InvalidParametersException("An id must be a positive integer.");
        }

        return id.ToString(CultureInfo.InvariantCulture);
    }

    private protected static string Key(RequestOptions? options) =>
        options?.IdempotencyKey is { } key ? IdempotencyKey.Check(key) : IdempotencyKey.Random();
}
