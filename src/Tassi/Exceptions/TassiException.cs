using System;

namespace Tassi.Exceptions;

/// <summary>Parent of every exception thrown by the library.</summary>
public class TassiException : Exception
{
    /// <inheritdoc/>
    public TassiException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public TassiException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
