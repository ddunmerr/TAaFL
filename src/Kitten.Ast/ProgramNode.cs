using Kitten.Ast.Statements;

namespace Kitten.Ast;

/// <summary>
/// Корень AST: программа с точкой входа main.
/// </summary>
public sealed class ProgramNode : AstNode
{
    public ProgramNode(IReadOnlyList<VariableDeclaration> globals, IReadOnlyList<FunctionDeclaration> functions)
    {
        Globals = globals;
        Functions = functions;
    }

    /// <summary>
    /// Глобальные переменные в порядке объявления.
    /// </summary>
    public IReadOnlyList<VariableDeclaration> Globals { get; }

    /// <summary>
    /// Объявления функций.
    /// </summary>
    public IReadOnlyList<FunctionDeclaration> Functions { get; }

    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}