using System;

namespace Tassi.Exceptions;

/// <summary>Webhook signature missing, invalid or too old.</summary>
public class SignatureVerificationException : TassiException
{
    /// <inheritdoc/>
    public SignatureVerificationException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public SignatureVerificationException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
