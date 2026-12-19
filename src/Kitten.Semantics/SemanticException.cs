namespace Kitten.Semantics;

/// <summary>
/// Ошибка семантики.
/// </summary>
public sealed class SemanticException : Exception
{
    /// <summary>
    /// Создаёт ошибку без сообщения.
    /// </summary>
    public SemanticException()
    {
    }

    /// <summary>
    /// Создаёт ошибку с сообщением.
    /// </summary>
    public SemanticException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Создаёт ошибку с сообщением и внутренним исключением.
    /// </summary>
    public SemanticException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}