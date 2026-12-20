using System.Globalization;

using Kitten.Ast;
using Kitten.Ast.Statements;

namespace Kitten.Execution;

/// <summary>
/// Вычислитель AST языка Kitten.
/// Обходит дерево посетителем, вычисляет выражения стековым методом
/// </summary>
public class AstEvaluator : IAstVisitor
{
    private readonly Stack<int> _values = new();
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Dictionary<string, FunctionDeclaration> _functions = new();
    private readonly Dictionary<string, int?> _globals = new();
    private readonly Stack<CallFrame> _frames = new();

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
    /// Регистрирует функции, инициализирует глобальные переменные, вызывает main.
    /// </summary>
    public void Visit(ProgramNode node)
    {
        foreach (FunctionDeclaration function in node.Functions)
        {
            if (Builtins.Names.Contains(function.Name))
            {
                throw new ExecutionException($"Function '{function.Name}' is already declared");
            }

            if (_functions.ContainsKey(function.Name))
            {
                throw new ExecutionException($"Function '{function.Name}' is already declared");
            }

            _functions[function.Name] = function;
        }

        foreach (VariableDeclaration global in node.Globals)
        {
            if (Builtins.Names.Contains(global.Name))
            {
                throw new ExecutionException($"Name '{global.Name}' is reserved");
            }

            if (_globals.ContainsKey(global.Name))
            {
                throw new ExecutionException($"Variable '{global.Name}' is already declared");
            }

            if (_functions.ContainsKey(global.Name))
            {
                throw new ExecutionException($"Name '{global.Name}' is already declared");
            }

            _globals[global.Name] = null;
        }

        if (!_functions.TryGetValue("main", out FunctionDeclaration? main))
        {
            throw new ExecutionException("Function 'main' not found");
        }

        if (main.Parameters.Count != 0 || main.ReturnsValue)
        {
            throw new ExecutionException("Function 'main' must have no parameters and return void");
        }

        _frames.Push(new CallFrame(false, string.Empty));
        foreach (VariableDeclaration global in node.Globals)
        {
            _globals[global.Name] = EvaluateValue(global.Initializer);
        }

        _frames.Pop();

        CallUserFunction("main", main, new List<int>());
    }

    /// <summary>
    /// Объявления функций регистрируются в Visit(ProgramNode) и не выполняются как инструкции.
    /// </summary>
    public void Visit(FunctionDeclaration node)
    {
    }

    /// <summary>
    /// Вычисляет инициализатор и объявляет переменную в текущей области.
    /// </summary>
    public void Visit(VariableDeclaration node)
    {
        int value = EvaluateValue(node.Initializer);
        DeclareVariable(node.Name, value);
    }

    /// <summary>
    /// Выполняет инструкции блока.
    /// </summary>
    public void Visit(BlockStatement node)
    {
        CallFrame frame = _frames.Peek();
        frame.Scopes.Push(new Dictionary<string, int>());

        foreach (Statement statement in node.Statements)
        {
            if (frame.HasReturned)
            {
                break;
            }

            statement.Accept(this);
        }

        frame.Scopes.Pop();
    }

    /// <summary>
    /// Выполняет возврат из функции.
    /// </summary>
    public void Visit(ReturnStatement node)
    {
        CallFrame frame = _frames.Peek();

        if (node.Value is null)
        {
            if (frame.ReturnsValue)
            {
                throw new ExecutionException($"Function '{frame.Name}' must return a value");
            }
        }
        else
        {
            if (!frame.ReturnsValue)
            {
                throw new ExecutionException("Void function cannot return a value");
            }

            frame.ReturnValue = EvaluateValue(node.Value);
        }

        frame.HasReturned = true;
    }

    /// <summary>
    /// Вычисляет выражение и отбрасывает результат.
    /// </summary>
    public void Visit(ExpressionStatement node)
    {
        int depth = _values.Count;
        node.Expression.Accept(this);
        while (_values.Count > depth)
        {
            _values.Pop();
        }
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
    /// </summary>
    public void Visit(UnaryExpression node)
    {
        int operand = EvaluateValue(node.Operand);
        int value;
        try
        {
            value = node.Operator switch
            {
                UnaryOperator.Minus => checked(-operand),
                UnaryOperator.Not => operand == 0 ? 1 : 0,
                _ => throw new ExecutionException("Unknown unary operator"),
            };
        }
        catch (OverflowException)
        {
            throw new ExecutionException("Integer overflow");
        }

        _values.Push(value);
    }

    /// <summary>
    /// Вычисляет бинарную операцию над результатами операндов.
    /// </summary>
    public void Visit(BinaryExpression node)
    {
        int left = EvaluateValue(node.Left);
        int right = EvaluateValue(node.Right);

        try
        {
            int result = node.Operator switch
            {
                BinaryOperator.Add => checked(left + right),
                BinaryOperator.Subtract => checked(left - right),
                BinaryOperator.Multiply => checked(left * right),
                BinaryOperator.Divide => left / right,
                BinaryOperator.Equal => left == right ? 1 : 0,
                BinaryOperator.NotEqual => left != right ? 1 : 0,
                BinaryOperator.Less => left < right ? 1 : 0,
                BinaryOperator.LessEqual => left <= right ? 1 : 0,
                BinaryOperator.Greater => left > right ? 1 : 0,
                BinaryOperator.GreaterEqual => left >= right ? 1 : 0,
                BinaryOperator.And => (left != 0 && right != 0) ? 1 : 0,
                BinaryOperator.Or => (left != 0 || right != 0) ? 1 : 0,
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
    /// Кладёт значение переменной на стек.
    /// </summary>
    public void Visit(VariableReferenceExpression node)
    {
        _values.Push(LookupVariable(node.Name));
    }

    /// <summary>
    /// Присваивает значение переменной.
    /// </summary>
    public void Visit(AssignmentExpression node)
    {
        int value = EvaluateValue(node.Value);
        AssignVariable(node.Name, value);
        _values.Push(value);
    }

    /// <summary>
    /// Вызывает встроенную или пользовательскую функцию.
    /// </summary>
    public void Visit(FunctionCallExpression node)
    {
        foreach (Dictionary<string, int> scope in _frames.Peek().Scopes)
        {
            if (scope.ContainsKey(node.Name))
            {
                throw new ExecutionException($"'{node.Name}' is a variable, not a function");
            }
        }

        if (_globals.ContainsKey(node.Name))
        {
            throw new ExecutionException($"'{node.Name}' is a variable, not a function");
        }

        if (Builtins.Names.Contains(node.Name))
        {
            InvokeBuiltin(node);
        }
        else if (_functions.TryGetValue(node.Name, out FunctionDeclaration? function))
        {
            if (node.Arguments.Count != function.Parameters.Count)
            {
                throw new ExecutionException($"Wrong argument count for '{node.Name}'");
            }

            List<int> arguments = EvaluateArguments(node);
            CallUserFunction(node.Name, function, arguments);
        }
        else
        {
            throw new ExecutionException($"Unknown function '{node.Name}'");
        }
    }

    public void Visit(IfStatement node)
    {
        int cond = EvaluateValue(node.Condition);
        if (cond != 0)
        {
            node.ThenBranch.Accept(this);
        }
        else
        {
            node.ElseBranch?.Accept(this);
        }
    }

    public void Visit(WhileStatement node)
    {
        CallFrame frame = _frames.Peek();
        while (!frame.HasReturned && EvaluateValue(node.Condition) != 0)
        {
            try
            {
                node.Body.Accept(this);
            }
            catch (ContinueSignal)
            {
            }
            catch (BreakSignal)
            {
                break;
            }
        }
    }

    public void Visit(ForStatement node)
    {
        CallFrame frame = _frames.Peek();
        frame.Scopes.Push(new Dictionary<string, int>());
        try
        {
            node.Init?.Accept(this);
            while (!frame.HasReturned && (node.Condition is null || EvaluateValue(node.Condition) != 0))
            {
                try
                {
                    node.Body.Accept(this);
                }
                catch (ContinueSignal)
                {
                }
                catch (BreakSignal)
                {
                    break;
                }

                if (frame.HasReturned)
                {
                    break;
                }

                node.Update?.Accept(this);
            }
        }
        finally
        {
            frame.Scopes.Pop();
        }
    }

    public void Visit(BreakStatement node)
    {
        throw new BreakSignal();
    }

    public void Visit(ContinueStatement node)
    {
        throw new ContinueSignal();
    }

    /// <summary>
    /// Кладёт 1/0 на стек.
    /// </summary>
    public void Visit(BooleanLiteralExpression node)
    {
        _values.Push(node.Value ? 1 : 0);
    }

    private void InvokeBuiltin(FunctionCallExpression node)
    {
        BuiltinSignature signature = Builtins.Functions[node.Name];
        int count = node.Arguments.Count;
        if (count < signature.MinArity || count > signature.MaxArity)
        {
            throw new ExecutionException($"Wrong argument count for '{node.Name}'");
        }

        List<int> args = EvaluateArguments(node);

        switch (node.Name)
        {
            case Builtins.Print:
                if (node.Arguments[0].ResolvedType == SemanticType.Bool)
                {
                    _output.WriteLine(args[0] != 0 ? "true" : "false");
                }
                else
                {
                    _output.WriteLine(args[0]);
                }

                break;
            case Builtins.ReadInt:
                _values.Push(ReadInt());
                break;
            case Builtins.Sqr:
                try
                {
                    _values.Push(checked(args[0] * args[0]));
                }
                catch (OverflowException)
                {
                    throw new ExecutionException("Integer overflow");
                }

                break;
            case Builtins.Min:
            case Builtins.Max:
                int result = args[0];
                for (int i = 1; i < args.Count; i++)
                {
                    result = node.Name == Builtins.Min ? Math.Min(result, args[i]) : Math.Max(result, args[i]);
                }

                _values.Push(result);
                break;
        }
    }

    private void CallUserFunction(string name, FunctionDeclaration function, List<int> arguments)
    {
        CallFrame frame = new(function.ReturnsValue, name);
        Dictionary<string, int> parameters = new();
        for (int i = 0; i < function.Parameters.Count; i++)
        {
            string parameter = function.Parameters[i];
            if (Builtins.Names.Contains(parameter))
            {
                throw new ExecutionException($"Name '{parameter}' is reserved");
            }

            if (parameters.ContainsKey(parameter))
            {
                throw new ExecutionException($"Variable '{parameter}' is already declared");
            }

            parameters[parameter] = arguments[i];
        }

        frame.Scopes.Push(parameters);
        _frames.Push(frame);

        function.Body.Accept(this);

        _frames.Pop();

        if (function.ReturnsValue)
        {
            if (!frame.HasReturned)
            {
                throw new ExecutionException($"Function '{name}' must return a value");
            }

            _values.Push(frame.ReturnValue);
        }
    }

    private int EvaluateValue(Expression expression)
    {
        int depth = _values.Count;
        expression.Accept(this);
        if (_values.Count != depth + 1)
        {
            throw new ExecutionException("Expression does not produce a value");
        }

        return _values.Pop();
    }

    private List<int> EvaluateArguments(FunctionCallExpression node)
    {
        List<int> values = new();

        foreach (Expression argument in node.Arguments)
        {
            values.Add(EvaluateValue(argument));
        }

        return values;
    }

    private void DeclareVariable(string name, int value)
    {
        if (Builtins.Names.Contains(name))
        {
            throw new ExecutionException($"Name '{name}' is reserved");
        }

        Dictionary<string, int> scope = _frames.Peek().Scopes.Peek();
        if (scope.ContainsKey(name))
        {
            throw new ExecutionException($"Variable '{name}' is already declared");
        }

        scope[name] = value;
    }

    private int LookupVariable(string name)
    {
        foreach (Dictionary<string, int> scope in _frames.Peek().Scopes)
        {
            if (scope.TryGetValue(name, out int value))
            {
                return value;
            }
        }

        if (_globals.TryGetValue(name, out int? global))
        {
            if (global is null)
            {
                throw new ExecutionException($"Variable '{name}' is not initialized");
            }

            return global.Value;
        }

        if (_functions.ContainsKey(name) || Builtins.Names.Contains(name))
        {
            throw new ExecutionException($"'{name}' is a function, not a variable");
        }

        throw new ExecutionException($"Unknown variable '{name}'");
    }

    private void AssignVariable(string name, int value)
    {
        foreach (Dictionary<string, int> scope in _frames.Peek().Scopes)
        {
            if (scope.ContainsKey(name))
            {
                scope[name] = value;
                return;
            }
        }

        if (_globals.ContainsKey(name))
        {
            _globals[name] = value;
            return;
        }

        throw new ExecutionException($"Unknown variable '{name}'");
    }

    private int ReadInt()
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

        return value;
    }

    private sealed class CallFrame
    {
        public CallFrame(bool returnsValue, string name)
        {
            ReturnsValue = returnsValue;
            Name = name;
        }

        public Stack<Dictionary<string, int>> Scopes { get; } = new();

        public bool ReturnsValue { get; }

        public string Name { get; }

        public bool HasReturned { get; set; }

        public int ReturnValue { get; set; }
    }

    private sealed class BreakSignal : Exception
    {
        public BreakSignal()
        {
        }

        public BreakSignal(string message)
            : base(message)
        {
        }

        public BreakSignal(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    private sealed class ContinueSignal : Exception
    {
        public ContinueSignal()
        {
        }

        public ContinueSignal(string message)
            : base(message)
        {
        }

        public ContinueSignal(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}