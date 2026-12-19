using Kitten.Ast;

namespace Kitten.Semantics;

/// <summary>
/// Общие таблицы символов для проходов.
/// </summary>
public sealed class SemanticContext
{
    /// <summary>
    /// Символы функций.
    /// </summary>
    public Dictionary<string, FunctionSymbol> Functions { get; } = new();

    /// <summary>
    /// Символы глобальных переменных.
    /// </summary>
    public Dictionary<string, VariableSymbol> Globals { get; } = new();
}