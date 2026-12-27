namespace Kitten.Ast;

/// <summary>Объявление пользовательской функции.</summary>
public sealed class FunctionDeclaration : Declaration
{
    public FunctionDeclaration(string name, IReadOnlyList<Parameter> parameters, SemanticType resultType, BlockStatement body)
    {
        Name = name;
        Parameters = parameters;
        ResultType = resultType;
        Body = body;
    }

    /// <summary>
    /// Имя функции.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Имена параметров
    /// </summary>
    public IReadOnlyList<Parameter> Parameters { get; }

    /// <summary>
    /// true — функция возвращает значение (int или bool); false — void.
    /// </summary>
    public bool ReturnsValue => ResultType != SemanticType.Void;

    /// <summary>
    /// Тело функции.
    /// </summary>
    public BlockStatement Body { get; }

    /// <summary>
    /// Символ объявленной функции.
    /// </summary>
    public FunctionSymbol? Symbol { get; set; }

    /// <summary>
    /// Тип результата (Void — не возвращает).
    /// </summary>
    public SemanticType ResultType { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}