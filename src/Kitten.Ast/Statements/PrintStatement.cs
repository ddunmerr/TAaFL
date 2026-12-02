namespace Kitten.Ast;

/// <summary>
/// Инструкция вывода значения выражения.
/// </summary>
public sealed class PrintStatement : Statement
{
    public PrintStatement(Expression expression)
    {
        Expression = expression;
    }

    /// <summary>Выводимое выражение.</summary>
    public Expression Expression { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}