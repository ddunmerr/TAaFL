using System.Globalization;

using Kitten.Ast;

namespace Kitten.Execution;

/// <summary>
/// Вычислитель AST языка Kitten.
/// Обходит дерево и вычисляет выражения стековым методом:
/// каждый узел выражения кладёт результат на вершину стека значений,
/// а родительский узел снимает результаты операндов и кладёт свой результат.
/// После выполнения каждой инструкции стек пуст.
/// Ввод-вывод делегируется внедрённым зависимостям.
/// </summary>
public class AstEvaluator : IAstVisitor
{
    private readonly Stack<int> _values = new();
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public AstEvaluator(TextReader input, TextWriter output)
    {
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Выполняет программу по её AST.
    /// </summary>
    public void Execute(ProgramNode program)
    {
        program.Accept(this);
    }

    /// <summary>
    /// Выполняет функцию main.
    /// </summary>
    public void Visit(ProgramNode node)
    {
        node.Main.Accept(this);
    }

    /// <summary>
    /// Выполняет тело функции main
    /// </summary>
    public void Visit(MainFunctionDeclaration node)
    {
        node.Body.Accept(this);
    }

    /// <summary>
    /// Выполняет инструкции блока по порядку.
    /// </summary>
    public void Visit(BlockStatement node)
    {
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }
    }

    /// <summary>
    /// Вычисляет выражение и выводит его значение.
    /// </summary>
    public void Visit(PrintStatement node)
    {
        node.Expression.Accept(this);
        _output.WriteLine(_values.Pop());
    }

    /// <summary>
    /// Вычисляет выражение и отбрасывает результат.
    /// </summary>
    public void Visit(ExpressionStatement node)
    {
        node.Expression.Accept(this);
        _values.Pop();
    }

    /// <summary>
    /// Кладёт значение литерала на стек.
    /// </summary>
    public void Visit(IntegerLiteralExpression node)
    {
        _values.Push(node.Value);
    }

    /// <summary>
    /// Вычисляет унарную операцию.
    /// summary>
    public void Visit(UnaryExpression node)
    {
        node.Operand.Accept(this);
        int operand = _values.Pop();

        try
        {
            _values.Push(checked(-operand));
        }
        catch (OverflowException)
        {
            throw new ExecutionException("Integer overflow");
        }
    }

    /// <summary>
    /// Вычисляет бинарную операцию над результатами операндов.
    /// </summary>
    public void Visit(BinaryExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);

        int right = _values.Pop();
        int left = _values.Pop();

        try
        {
            int result = node.Operator switch
            {
                BinaryOperator.Add => checked(left + right),
                BinaryOperator.Subtract => checked(left - right),
                BinaryOperator.Multiply => checked(left * right),
                BinaryOperator.Divide => left / right,
                _ => throw new ExecutionException("Unknown binary operator"),
            };

            _values.Push(result);
        }
        catch (OverflowException)
        {
            throw new ExecutionException("Integer overflow");
        }
        catch (DivideByZeroException)
        {
            throw new ExecutionException("Division by zero");
        }
    }

    /// <summary>
    /// Читает целое число из ввода и кладёт его на стек.
    /// </summary>
    public void Visit(ReadIntCallExpression node)
    {
        string? line = _input.ReadLine();

        if (line is null)
        {
            throw new ExecutionException("Unexpected end of input");
        }

        if (!int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            throw new ExecutionException($"Invalid integer input: '{line}'");
        }

        _values.Push(value);
    }

    /// <summary>
    /// Вычисляет минимум двух аргументов.
    /// </summary>
    public void Visit(MinCallExpression node)
    {
        node.First.Accept(this);
        node.Second.Accept(this);

        int second = _values.Pop();
        int first = _values.Pop();
        _values.Push(Math.Min(first, second));
    }

    /// <summary>
    /// Вычисляет максимум двух аргументов.
    /// </summary>
    public void Visit(MaxCallExpression node)
    {
        node.First.Accept(this);
        node.Second.Accept(this);

        int second = _values.Pop();
        int first = _values.Pop();
        _values.Push(Math.Max(first, second));
    }

    /// <summary>
    /// Вычисляет квадрат аргумента.
    /// </summary>
    public void Visit(SqrCallExpression node)
    {
        node.Argument.Accept(this);
        int x = _values.Pop();

        try
        {
            _values.Push(checked(x * x));
        }
        catch (OverflowException)
        {
            throw new ExecutionException("Integer overflow");
        }
    }
}