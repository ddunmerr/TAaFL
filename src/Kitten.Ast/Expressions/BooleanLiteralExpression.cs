namespace Kitten.Ast;

/// <summary>
/// Булев литерал true/false.
/// </summary>
public sealed class BooleanLiteralExpression : Expression
{
    public BooleanLiteralExpression(bool value)
    {
        Value = value;
    }

    /// <summary>
    /// Значение литерала.
    /// </summary>
    public bool Value { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}