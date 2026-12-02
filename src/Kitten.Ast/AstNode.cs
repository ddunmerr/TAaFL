namespace Kitten.Ast;

/// <summary>
/// Базовый класс всех узлов AST
/// </summary>
public abstract class AstNode
{
    /// <summary>
    /// Принимает посетителя дерева.
    /// </summary>
    public abstract void Accept(IAstVisitor visitor);
}