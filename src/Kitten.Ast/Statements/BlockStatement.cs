namespace Kitten.Ast;

/// <summary>
/// Блок инструкций в фигурных скобках.
/// </summary>
public sealed class BlockStatement : Statement
{
    public BlockStatement(IReadOnlyList<Statement> statements)
    {
        Statements = statements;
    }

    /// <summary>Инструкции блока в порядке следования.</summary>
    public IReadOnlyList<Statement> Statements { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}
