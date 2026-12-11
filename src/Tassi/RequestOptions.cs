namespace Tassi;

/// <summary>Optional settings of a call that creates or changes something.</summary>
public sealed class RequestOptions
{
    /// <summary>
    /// Same key, same result: Tassi replays the first answer instead of creating a duplicate.
    /// A random key is generated when absent. Between 1 and 255 characters.
    /// </summary>
    public string? IdempotencyKey { get; set; }
}
