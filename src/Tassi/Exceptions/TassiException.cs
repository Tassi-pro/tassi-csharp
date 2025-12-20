namespace Tassi.Exceptions;

/// <summary>
/// Exception de base pour toutes les erreurs Tassi
/// </summary>
public class TassiException : Exception
{
    public TassiException() : base() { }

    public TassiException(string message) : base(message) { }

    public TassiException(string message, Exception innerException)
        : base(message, innerException) { }
}