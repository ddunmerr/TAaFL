namespace Kitten.Ast;

/// <summary>
/// Символ функции.
/// </summary>
public sealed class FunctionSymbol
{
    /// <summary>
    /// Имя функции.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Параметры.
    /// </summary>
    public required IReadOnlyList<VariableSymbol> Parameters { get; init; }

    /// <summary>
    /// Возвращает ли значение.
    /// </summary>
    public required bool ReturnsValue { get; init; }

    /// <summary>
    /// Встроенная ли функция.
    /// </summary>
    public required bool IsBuiltin { get; init; }

    /// <summary>
    /// Тип результата.
    /// </summary>
    public required SemanticType ResultType { get; init; }
}