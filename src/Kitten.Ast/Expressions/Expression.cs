namespace Kitten.Ast;

/// <summary>
/// Базовый класс узлов выражений.
/// </summary>
public abstract class Expression : AstNode
{
    /// <summary>
    /// Вычисленный тип выражения.
    /// </summary>
    public SemanticType? ResolvedType { get; set; }
}