namespace Kitten.Ast;

/// <summary>
/// Литерал числа с плавающей точкой.
/// </summary>
public class FloatLiteralExpression : Expression
{
    public FloatLiteralExpression(float value)
    {
        Value = value;
    }

    /// <summary>
    /// Значение литерала.
    /// </summary>
    public float Value { get; }

    /// <summary>
    /// Принимает посетителя.
    /// </summary>
    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}