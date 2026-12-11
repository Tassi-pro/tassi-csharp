using System;

namespace Tassi.Exceptions;

/// <summary>
/// No answer from the API: network down or timeout, after the retries.
/// A creation may have succeeded: retry with the same idempotency key.
/// </summary>
public class NetworkException : TassiException
{
    /// <inheritdoc/>
    public NetworkException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
