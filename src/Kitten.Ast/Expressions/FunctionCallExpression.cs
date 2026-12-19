namespace Kitten.Ast;

/// <summary>
/// Вызов функции
/// </summary>
public sealed class FunctionCallExpression : Expression
{
    public FunctionCallExpression(string name, IReadOnlyList<Expression> arguments)
    {
        Name = name;
        Arguments = arguments;
    }

    /// <summary>Имя вызываемой функции.</summary>
    public string Name { get; }

    /// <summary>Аргументы вызова.</summary>
    public IReadOnlyList<Expression> Arguments { get; }

    /// <summary>
    /// Разрешённый символ вызываемой функции.
    /// </summary>
    public FunctionSymbol? Target
    {
        get; set;
    }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}