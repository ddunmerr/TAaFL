namespace Kitten.Ast;

/// <summary>
/// Бинарная арифметическая операция.
/// Дерево строится левоассоциативным: 10 - 3 - 2 даёт (10 - 3) - 2.
/// </summary>
public sealed class BinaryExpression : Expression
{
    public BinaryExpression(Expression left, BinaryOperator operatorKind, Expression right)
    {
        Left = left;
        Operator = operatorKind;
        Right = right;
    }

    /// <summary>
    /// Левый операнд.
    /// </summary>
    public Expression Left { get; }

    /// <summary>
    /// Вид бинарного оператора.
    /// </summary>
    public BinaryOperator Operator { get; }

    /// <summary>
    /// Правый операнд.
    /// </summary>
    public Expression Right { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}