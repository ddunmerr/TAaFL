namespace Kitten.Ast;

/// <summary>
/// Присваивание переменной; результат — присвоенное значение.
/// </summary>
public sealed class AssignmentExpression : Expression
{
    public AssignmentExpression(string name, Expression value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>
    /// Имя целевой переменной.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Присваиваемое выражение.
    /// </summary>
    public Expression Value { get; }

    /// <summary>
    /// Разрешённый символ переменной.
    /// </summary>
    public VariableSymbol? Symbol { get; set; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}