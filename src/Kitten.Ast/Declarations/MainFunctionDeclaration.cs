namespace Kitten.Ast;

/// <summary>
/// Объявление функции main: func main() -> void { ... }.
/// </summary>
public sealed class MainFunctionDeclaration : Declaration
{
    public MainFunctionDeclaration(BlockStatement body)
    {
        Body = body;
    }

    /// <summary>Тело функции.</summary>
    public BlockStatement Body { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}
