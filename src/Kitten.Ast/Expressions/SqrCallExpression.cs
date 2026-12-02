namespace Kitten.Ast;

/// <summary>
/// Вызов sqr(x): квадрат числа.
/// </summary>
public sealed class SqrCallExpression : FunctionCallExpression
{
    public SqrCallExpression(Expression argument)
    {
        Argument = argument;
    }

    /// <summary>Аргумент вызова.</summary>
    public Expression Argument { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}