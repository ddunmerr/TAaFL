namespace Kitten.Ast;

/// <summary>
/// Вызов min(a, b): минимум из двух чисел.
/// </summary>
public sealed class MinCallExpression : FunctionCallExpression
{
    public MinCallExpression(Expression first, Expression second)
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