namespace Kitten.Ast.Statements;

/// <summary>
/// Условная инструкция if.
/// </summary>
public sealed class IfStatement : Statement
{
    public IfStatement(Expression condition, Statement thenBranch, Statement? elseBranch)
    {
        Condition = condition;
        ThenBranch = thenBranch;
        ElseBranch = elseBranch;
    }

    /// <summary>
    /// Условие (тип bool).
    /// </summary>
    public Expression Condition { get; }

    /// <summary>
    /// Ветка then.
    /// </summary>
    public Statement ThenBranch { get; }

    /// <summary>
    /// Ветка else (может отсутствовать).
    /// </summary>
    public Statement? ElseBranch { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}