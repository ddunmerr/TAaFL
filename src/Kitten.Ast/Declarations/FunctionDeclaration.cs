namespace Kitten.Ast;

/// <summary>Объявление пользовательской функции.</summary>
public sealed class FunctionDeclaration : Declaration
{
    public FunctionDeclaration(string name, IReadOnlyList<string> parameters, bool returnsValue, BlockStatement body)
    {
        Name = name;
        Parameters = parameters;
        ReturnsValue = returnsValue;
        Body = body;
    }

    /// <summary>
    /// Имя функции.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Имена параметров
    /// </summary>
    public IReadOnlyList<string> Parameters { get; }

    /// <summary>
    /// true — функция возвращает int; false — void.
    /// </summary>
    public bool ReturnsValue { get; }

    /// <summary>
    /// Тело функции.
    /// </summary>
    public BlockStatement Body { get; }

    /// <summary>
    /// Символ объявленной функции.
    /// </summary>
    public FunctionSymbol? Symbol { get; set; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}