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
    private int _loopDepth;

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
    /// Проверяет типы операндов и вычисляет тип результата.
    /// </summary>
    public override void Visit(BinaryExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
        SemanticType? l = node.Left.ResolvedType;
        SemanticType? r = node.Right.ResolvedType;
        if (l == SemanticType.Void || r == SemanticType.Void)
        {
            throw Error("Expression does not produce a value");
        }

        switch (node.Operator)
        {
            case BinaryOperator.Add:
            case BinaryOperator.Subtract:
            case BinaryOperator.Multiply:
            case BinaryOperator.Divide:
                if (l != SemanticType.Int || r != SemanticType.Int)
                {
                    throw Error($"Operator '{Symbol(node.Operator)}' requires int operands");
                }

                node.ResolvedType = SemanticType.Int;
                break;

            case BinaryOperator.Equal:
            case BinaryOperator.NotEqual:
            case BinaryOperator.Less:
            case BinaryOperator.LessEqual:
            case BinaryOperator.Greater:
            case BinaryOperator.GreaterEqual:
                if (l != SemanticType.Int || r != SemanticType.Int)
                {
                    throw Error($"Operator '{Symbol(node.Operator)}' requires int operands");
                }

                node.ResolvedType = SemanticType.Bool;
                break;

            case BinaryOperator.And:
            case BinaryOperator.Or:
                if (l != SemanticType.Bool || r != SemanticType.Bool)
                {
                    throw Error($"Operator '{Symbol(node.Operator)}' requires bool operands");
                }

                node.ResolvedType = SemanticType.Bool;
                break;

            default:
                throw Error("Unknown binary operator");
        }
    }

    /// <summary>
    /// Проверяет тип операнда унарной операции.
    /// </summary>
    public override void Visit(UnaryExpression node)
    {
        node.Operand.Accept(this);
        if (node.Operator == UnaryOperator.Not)
        {
            if (node.Operand.ResolvedType != SemanticType.Bool)
            {
                throw Error("Operator '!' requires bool operand");
            }

            node.ResolvedType = SemanticType.Bool;
        }
        else
        {
            if (node.Operand.ResolvedType != SemanticType.Int)
            {
                throw Error("Operator '-' requires int operand");
            }

            node.ResolvedType = SemanticType.Int;
        }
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
            a.Accept(this);
            bool ok = target.IsBuiltin && target.Name == Builtins.Print
                ? a.ResolvedType is SemanticType.Int or SemanticType.Bool
                : a.ResolvedType == SemanticType.Int;
            if (!ok)
            {
                throw Error("Expression does not produce a value");
            }
        }

        node.ResolvedType = target.ReturnsValue ? SemanticType.Int : SemanticType.Void;
    }

    /// <summary>
    /// Литерал имеет тип bool.
    /// </summary>
    public override void Visit(BooleanLiteralExpression node)
    {
        node.ResolvedType = SemanticType.Bool;
    }

    public override void Visit(IfStatement node)
    {
        RequireBool(node.Condition);
        node.ThenBranch.Accept(this);
        node.ElseBranch?.Accept(this);
    }

    public override void Visit(WhileStatement node)
    {
        RequireBool(node.Condition);
        _loopDepth++;
        node.Body.Accept(this);
        _loopDepth--;
    }

    public override void Visit(ForStatement node)
    {
        node.Init?.Accept(this);
        if (node.Condition is not null)
        {
            RequireBool(node.Condition);
        }

        node.Update?.Accept(this);
        _loopDepth++;
        node.Body.Accept(this);
        _loopDepth--;
    }

    public override void Visit(BreakStatement node)
    {
        if (_loopDepth == 0)
        {
            throw Error("'break' outside of loop");
        }
    }

    public override void Visit(ContinueStatement node)
    {
        if (_loopDepth == 0)
        {
            throw Error("'continue' outside of loop");
        }
    }

    private void RequireBool(Expression expression)
    {
        expression.Accept(this);
        if (expression.ResolvedType != SemanticType.Bool)
        {
            throw Error("Condition must be bool");
        }
    }

    private void RequireInt(Expression expression)
    {
        expression.Accept(this);
        if (expression.ResolvedType != SemanticType.Int)
        {
            throw Error("Expression does not produce a value");
        }
    }

    private static string Symbol(BinaryOperator op)
    {
        return op switch
        {
            BinaryOperator.Add => "+",
            BinaryOperator.Subtract => "-",
            BinaryOperator.Multiply => "*",
            BinaryOperator.Divide => "/",
            BinaryOperator.Equal => "==",
            BinaryOperator.NotEqual => "!=",
            BinaryOperator.Less => "<",
            BinaryOperator.LessEqual => "<=",
            BinaryOperator.Greater => ">",
            BinaryOperator.GreaterEqual => ">=",
            BinaryOperator.And => "&",
            BinaryOperator.Or => "|",
            _ => "?",
        };
    }
}