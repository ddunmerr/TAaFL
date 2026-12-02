namespace Kitten.Ast;

/// <summary>
/// Вызов max(a, b): максимум из двух чисел.
/// </summary>
public sealed class MaxCallExpression : FunctionCallExpression
{
    public MaxCallExpression(Expression first, Expression second)
    {
        First = first;
        Second = second;
    }

    /// <summary>Первый аргумент.</summary>
    public Expression First { get; }

    /// <summary>Второй аргумент.</summary>
    public Expression Second { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}