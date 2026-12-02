namespace Kitten.Execution;

/// <summary>
/// Ошибка времени выполнения программы на Kitten.
/// </summary>
public class ExecutionException : Exception
{
    public ExecutionException()
    {
    }

    public ExecutionException(string message)
        : base(message)
    {
    }

    public ExecutionException(string message, Exception innerException)
    : base(message, innerException)
    {
    }
}