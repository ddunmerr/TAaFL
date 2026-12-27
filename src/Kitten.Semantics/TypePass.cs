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
    /// Проверяет, что функция с результатом возвращает значение.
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
        if (f.ResultType != SemanticType.Void)
        {
            if (node.Value is null)
            {
                throw Error($"Function '{f.Name}' must return a value");
            }

            RequireType(f.ResultType, node.Value);
        }
        else if (node.Value is not null)
        {
            throw Error("Void function cannot return a value");
        }

        _returned.Pop();
        _returned.Push(true);
    }

    /// <summary>
    /// Инициализатор должен совпадать с объявленным типом.
    /// </summary>
    public override void Visit(VariableDeclaration node)
    {
        RequireType(node.DeclaredType, node.Initializer);
    }

    /// <summary>
    /// Литерал int.
    /// </summary>
    public override void Visit(IntegerLiteralExpression node)
    {
        node.ResolvedType = SemanticType.Int;
    }

    /// <summary>
    /// Посещает литерал числа с плавающей точкой.
    /// </summary>
    public override void Visit(FloatLiteralExpression node)
    {
        node.ResolvedType = SemanticType.Float;
    }

    /// <summary>
    /// Литерал bool.
    /// </summary>
    public override void Visit(BooleanLiteralExpression node)
    {
        node.ResolvedType = SemanticType.Bool;
    }

    /// <summary>
    /// Тип переменной - её объявленный тип.
    /// </summary>
    public override void Visit(VariableReferenceExpression node)
    {
        node.ResolvedType = node.Symbol!.Type;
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

        // Логические операции
        if (node.Operator is BinaryOperator.And or BinaryOperator.Or)
        {
            if (l != SemanticType.Bool || r != SemanticType.Bool)
            {
                throw Error($"Operator '{Symbol(node.Operator)}' requires bool operands");
            }

            node.ResolvedType = SemanticType.Bool;
            return;
        }

        // Операнды должны быть одного типа
        if (l != r)
        {
            throw Error($"Operator '{Symbol(node.Operator)}' requires operands of the same type");
        }

        bool isNumeric = l == SemanticType.Int || l == SemanticType.Float;

        switch (node.Operator)
        {
            case BinaryOperator.Add:
            case BinaryOperator.Subtract:
            case BinaryOperator.Multiply:
            case BinaryOperator.Divide:
                if (!isNumeric)
                {
                    throw Error($"Operator '{Symbol(node.Operator)}' requires int or float operands");
                }

                node.ResolvedType = l;
                break;
            case BinaryOperator.Modulo:
                if (l != SemanticType.Int || r != SemanticType.Int)
                {
                    throw Error("Operator '%' requires int operands");
                }

                node.ResolvedType = SemanticType.Int;
                break;
            case BinaryOperator.Equal:
            case BinaryOperator.NotEqual:
            case BinaryOperator.Less:
            case BinaryOperator.LessEqual:
            case BinaryOperator.Greater:
            case BinaryOperator.GreaterEqual:
                if (!isNumeric)
                {
                    throw Error($"Operator '{Symbol(node.Operator)}' requires int or float operands");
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
            if (node.Operand.ResolvedType is not (SemanticType.Int or SemanticType.Float))
            {
                throw Error("Operator '-' requires int or float operand");
            }

            node.ResolvedType = node.Operand.ResolvedType;
        }
    }

    /// <summary>
    /// Присваивание должно совпадать с типом переменной.
    /// </summary>
    public override void Visit(AssignmentExpression node)
    {
        RequireType(node.Symbol!.Type, node.Value);
        node.ResolvedType = node.Symbol!.Type;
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

        for (int i = 0; i < count; i++)
        {
            Expression a = node.Arguments[i];
            if (target.IsBuiltin)
            {
                switch (target.Name)
                {
                    case Builtins.Print:
                        a.Accept(this);
                        if (a.ResolvedType is not (SemanticType.Int or SemanticType.Float or SemanticType.Bool))
                        {
                            throw Error("Expression does not produce a value");
                        }

                        break;
                    case Builtins.ToFloat:
                        RequireType(SemanticType.Int, a);
                        break;

                    case Builtins.ToInt:
                        RequireType(SemanticType.Float, a);
                        break;

                    default:
                        RequireType(SemanticType.Int, a);
                        break;
                }
            }
            else
            {
                RequireType(target.Parameters[i].Type, a);
            }
        }

        node.ResolvedType = target.ResultType;
    }

    /// <summary>
    /// Условие if должно быть bool.
    /// </summary>
    public override void Visit(IfStatement node)
    {
        RequireBool(node.Condition);
        node.ThenBranch.Accept(this);
        node.ElseBranch?.Accept(this);
    }

    /// <summary>
    /// Условие while должно быть bool; тело увеличивает глубину циклов.
    /// </summary>
    public override void Visit(WhileStatement node)
    {
        RequireBool(node.Condition);
        _loopDepth++;
        node.Body.Accept(this);
        _loopDepth--;
    }

    /// <summary>
    /// for: инициализация, условие, шаг и тело с глубиной циклов.
    /// </summary>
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

    /// <summary>
    /// break допустим только внутри цикла.
    /// </summary>
    public override void Visit(BreakStatement node)
    {
        if (_loopDepth == 0)
        {
            throw Error("'break' outside of loop");
        }
    }

    /// <summary>
    /// continue допустим только внутри цикла.
    /// </summary>
    public override void Visit(ContinueStatement node)
    {
        if (_loopDepth == 0)
        {
            throw Error("'continue' outside of loop");
        }
    }

    private void RequireType(SemanticType expected, Expression expression)
    {
        expression.Accept(this);
        if (expression.ResolvedType == SemanticType.Void)
        {
            throw Error("Expression does not produce a value");
        }

        if (expression.ResolvedType != expected)
        {
            throw Error($"Type mismatch: {TypeName(expression.ResolvedType!.Value)} cannot be assigned to {TypeName(expected)}");
        }
    }

    private static string TypeName(SemanticType type)
    {
        return type switch
        {
            SemanticType.Int => "int",
            SemanticType.Float => "float",
            SemanticType.Bool => "bool",
            SemanticType.Void => "void",
            _ => "?",
        };
    }

    private void RequireBool(Expression expression)
    {
        expression.Accept(this);
        if (expression.ResolvedType != SemanticType.Bool)
        {
            throw Error("Condition must be bool");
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
            BinaryOperator.Modulo => "%",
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