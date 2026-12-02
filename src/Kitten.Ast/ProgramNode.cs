namespace Kitten.Ast;

/// <summary>
/// Корень AST: программа с точкой входа main.
/// </summary>
public sealed class ProgramNode : AstNode
{
    public ProgramNode(MainFunctionDeclaration main)
    {
        Main = main;
    }

    /// <summary>Объявление функции main.</summary>
    public MainFunctionDeclaration Main { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}