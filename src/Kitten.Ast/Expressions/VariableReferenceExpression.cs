namespace Kitten.Ast;

/// <summary>
/// Чтение значения переменной.
/// </summary>
public sealed class VariableReferenceExpression : Expression
{
    public VariableReferenceExpression(string name)
    {
        Name = name;
    }

    /// <summary>
    /// Имя переменной.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Разрешённый символ переменной.
    /// </summary>
    public VariableSymbol? Symbol { get; set; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}