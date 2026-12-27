namespace Kitten.Ast;

/// <summary>
/// Символ переменной.
/// </summary>
public sealed class VariableSymbol
{
    /// <summary>
    /// Имя переменной.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Область видимости.
    /// </summary>
    public required VariableKind Kind { get; init; }

    /// <summary>
    /// Тип переменной.
    /// </summary>
    public required SemanticType Type { get; init; }
}