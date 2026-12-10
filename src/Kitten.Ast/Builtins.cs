namespace Kitten.Ast;

/// <summary>
/// Имена встроенных функций языка.
/// </summary>
public static class Builtins
{
    /// <summary>
    /// Зарезервированные имена встроенных функций.
    /// </summary>
    public static readonly IReadOnlySet<string> Names =
        new HashSet<string> { "print", "readInt", "min", "max", "sqr" };
}