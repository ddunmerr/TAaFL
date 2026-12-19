using Kitten.Ast;
using Kitten.Ast.Statements;

namespace Kitten.Semantics;

/// <summary>
/// Проход типов: вычисляет типы выражений и проверяет сигнатуры и возврат.
/// </summary>
public sealed class TypePass : AbstractPass
{
    private readonly Stack<FunctionSymbol> _functions = new();
    private readonly Stack<bool> _returned = new();

    /// <summary>
    /// Проверяет, что int-функция возвращает значение.
    /// </summary>
    public override void Visit(FunctionDeclaration node)
    {
        _functions.Push(node.Symbol!);
        _returned.Push(false);
        node.Body.Accept(this);
        bool returned = _returned.Pop();
        _functions.Pop();
        if (node.Symbol!.ReturnsValue && !returned)
        {
            throw Error($"Function '{node.Symbol.Name}' must return a value");
        }
    }

    /// <summary>
    /// Проверяет соответствие return типу функции.
    /// </summary>
    public override void Visit(ReturnStatement node)
    {
        FunctionSymbol f = _functions.Peek();
        if (f.ReturnsValue)
        {
            if (node.Value is null)
            {
                throw Error($"Function '{f.Name}' must return a value");
            }

            RequireInt(node.Value);
        }
        else if (node.Value is not null)
        {
            throw Error("Void function cannot return a value");
        }

        _returned.Pop();
        _returned.Push(true);
    }

    /// <summary>
    /// Инициализатор должен иметь тип int.
    /// </summary>
    public override void Visit(VariableDeclaration node)
    {
        RequireInt(node.Initializer);
    }

    /// <summary>
    /// Литерал имеет тип int.
    /// </summary>
    public override void Visit(IntegerLiteralExpression node)
    {
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Переменная имеет тип int.
    /// </summary>
    public override void Visit(VariableReferenceExpression node)
    {
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Унарная операция требует int.
    /// </summary>
    public override void Visit(UnaryExpression node)
    {
        RequireInt(node.Operand);
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Бинарная операция требует int.
    /// </summary>
    public override void Visit(BinaryExpression node)
    {
        RequireInt(node.Left);
        RequireInt(node.Right);
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Присваивание имеет тип int.
    /// </summary>
    public override void Visit(AssignmentExpression node)
    {
        RequireInt(node.Value);
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Проверяет арность и типы аргументов, вычисляет тип вызова.
    /// </summary>
    public override void Visit(FunctionCallExpression node)
    {
        FunctionSymbol target = node.Target!;
        int count = node.Arguments.Count;
        bool arityOk = target.IsBuiltin
            ? count >= Builtins.Functions[target.Name].MinArity && count <= Builtins.Functions[target.Name].MaxArity
            : count == target.Parameters.Count;
        if (!arityOk)
        {
            throw Error($"Wrong argument count for '{target.Name}'");
        }

        foreach (Expression a in node.Arguments)
        {
            RequireInt(a);
        }

        node.ResolvedType = target.ReturnsValue ? SemanticType.Int : SemanticType.Void;
    }

    private void RequireInt(Expression expression)
    {
        expression.Accept(this);
        if (expression.ResolvedType != SemanticType.Int)
        {
            throw Error("Expression does not produce a value");
        }
    }
}