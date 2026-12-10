namespace Kitten.Ast;

/// <summary>
/// Объявление переменной с обязательной инициализацией (локальной или глобальной).
/// </summary>
public sealed class VariableDeclaration : Statement
{
    public VariableDeclaration(string name, Expression initializer)
    {
        Name = name;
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

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}