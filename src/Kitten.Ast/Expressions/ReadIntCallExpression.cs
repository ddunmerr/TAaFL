namespace Kitten.Ast;

/// <summary>
/// Вызов readInt(): чтение целого числа из ввода.
/// </summary>
public sealed class ReadIntCallExpression : FunctionCallExpression
{
    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}