namespace Kitten.Ast.Statements;

/// <summary>
/// Объявление переменной с обязательной инициализацией (локальной или глобальной).
/// </summary>
public sealed class VariableDeclaration : Statement
{
    public VariableDeclaration(string name, SemanticType declaredType, Expression initializer)
    {
        Name = name;
        DeclaredType = declaredType;
        Initializer = initializer;
    }

    /// <summary>
    /// Имя переменной.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Инициализатор.
    /// </summary>
    public Expression Initializer { get; }

    /// <summary>
    /// Символ объявленной переменной.
    /// </summary>
    public VariableSymbol? Symbol { get; set; }

    /// <summary>
    /// Объявленный тип.
    /// </summary>
    public SemanticType DeclaredType { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}