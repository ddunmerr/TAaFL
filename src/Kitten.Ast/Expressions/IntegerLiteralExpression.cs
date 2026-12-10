namespace Kitten.Ast;

/// <summary>
/// Литерал целого числа.
/// </summary>
public sealed class IntegerLiteralExpression : Expression
{
    public IntegerLiteralExpression(int value)
    {
        Value = value;
    }

    /// <summary>
    /// Значение литерала.
    /// </summary>
    public int Value { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}