namespace Kitten.Ast.Statements;

/// <summary>
/// Прерывание текущей итерации цикла.
/// </summary>
public sealed class ContinueStatement : Statement
{
    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}