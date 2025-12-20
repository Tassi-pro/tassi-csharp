namespace Tassi.Exceptions;

/// <summary>
/// Exception pour les erreurs de validation
/// </summary>
public class ValidationException : TassiException
{
    public ValidationException() : base() { }

    public ValidationException(string message) : base(message) { }

    public ValidationException(string message, Exception innerException)
        : base(message, innerException) { }
}