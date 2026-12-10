namespace Kitten.Ast;

/// <summary>
/// Унарная операция. Повторные минусы образуют вложенные узлы: --5.
/// </summary>
public sealed class UnaryExpression : Expression
{
    public UnaryExpression(UnaryOperator operatorKind, Expression operand)
    {
        Operator = operatorKind;
        Operand = operand;
    }

    /// <summary>
    /// Вид унарного оператора.
    /// </summary>
    public UnaryOperator Operator { get; }

    /// <summary>
    /// Операнд.
    /// </summary>
    public Expression Operand { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}