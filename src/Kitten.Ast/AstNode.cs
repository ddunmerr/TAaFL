namespace Kitten.Ast;

/// <summary>
/// Базовый класс всех узлов AST языка Kitten.
/// </summary>
public abstract class AstNode
{
    /// <summary>
    /// Принимает посетителя дерева (шаблон «Посетитель»).
    /// </summary>
    public abstract void Accept(IAstVisitor visitor);
}