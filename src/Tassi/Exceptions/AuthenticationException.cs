namespace Tassi.Exceptions;

/// <summary>
/// Exception pour les erreurs d'authentification
/// </summary>
public class AuthenticationException : TassiException
{
    public AuthenticationException() : base() { }

    public AuthenticationException(string message) : base(message) { }

    public AuthenticationException(string message, Exception innerException)
        : base(message, innerException) { }
}