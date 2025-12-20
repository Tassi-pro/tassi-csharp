using System.Net;

namespace Tassi.Exceptions;

/// <summary>
/// Exception pour les erreurs de connexion à l'API
/// </summary>
public class ApiConnectionException : TassiException
{
    public HttpStatusCode? HttpStatus { get; }
    public HttpRequestMessage? HttpRequest { get; }
    public HttpResponseMessage? HttpResponse { get; }

    public ApiConnectionException() : base() { }

    public ApiConnectionException(string message) : base(message) { }

    public ApiConnectionException(
        string message,
        HttpStatusCode? httpStatus = null,
        HttpRequestMessage? httpRequest = null,
        HttpResponseMessage? httpResponse = null)
        : base(message)
    {
        HttpStatus = httpStatus;
        HttpRequest = httpRequest;
        HttpResponse = httpResponse;
    }

    public ApiConnectionException(string message, Exception innerException)
        : base(message, innerException) { }
}