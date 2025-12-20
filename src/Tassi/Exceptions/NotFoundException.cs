namespace Tassi.Exceptions;

/// <summary>
/// Exception pour les ressources non trouvées
/// </summary>
public class NotFoundException : TassiException
{
    public NotFoundException() : base() { }

    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string message, Exception innerException)
        : base(message, innerException) { }
}