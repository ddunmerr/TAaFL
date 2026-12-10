namespace Kitten.Ast;

/// <summary>
/// Инструкция возврата из функции.
/// </summary>
public sealed class ReturnStatement : Statement
{
    public ReturnStatement(Expression? value)
    {
        Value = value;
    }

    /// <summary>
    /// Возвращаемое выражение либо null для void-функции.
    /// </summary>
    public Expression? Value { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}