namespace Kitten.Ast;

/// <summary>
/// Выражение как инструкция: результат вычисления отбрасывается.
/// </summary>
public sealed class ExpressionStatement : Statement
{
    public ExpressionStatement(Expression expression)
    {
        Expression = expression;
    }

    /// <summary>
    /// Выражение инструкции.
    /// </summary>
    public Expression Expression { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}