using Kitten.Ast;

namespace Kitten.Semantics;

/// <summary>
/// Фасад семантического анализа.
/// </summary>
public static class SemanticAnalyzer
{
    /// <summary>
    /// Выполняет все проходы над программой.
    /// </summary>
    public static void Analyze(ProgramNode program)
    {
        SemanticContext ctx = new();
        new DeclarationPass(ctx).Visit(program);
        new ResolutionPass(ctx).Visit(program);
        new TypePass().Visit(program);
    }
}