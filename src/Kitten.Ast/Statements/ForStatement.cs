namespace Kitten.Ast.Statements;

/// <summary>
/// Цикл for.
/// </summary>
public sealed class ForStatement : Statement
{
    public ForStatement(Statement? init, Expression? condition, Statement? update, Statement body)
    {
        Init = init;
        Condition = condition;
        Update = update;
        Body = body;
    }

    /// <summary>
    /// Инициализация (может отсутствовать).
    /// </summary>
    public Statement? Init { get; }

    /// <summary>
    /// Условие (может отсутствовать, всегда true).
    /// </summary>
    public Expression? Condition { get; }

    /// <summary>
    /// Шаг (может отсутствовать).
    /// </summary>
    public Statement? Update { get; }

    /// <summary>
    /// Тело цикла.
    /// </summary>
    public Statement Body { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}