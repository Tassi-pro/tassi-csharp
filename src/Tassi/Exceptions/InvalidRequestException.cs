namespace Tassi.Exceptions;

/// <summary>
/// Exception pour les requêtes invalides
/// </summary>
public class InvalidRequestException : TassiException
{
    public InvalidRequestException() : base() { }

    public InvalidRequestException(string message) : base(message) { }

    public InvalidRequestException(string message, Exception innerException)
        : base(message, innerException) { }
}