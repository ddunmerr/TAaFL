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
    private readonly Stack<RuntimeValue> _values = new();
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Dictionary<string, FunctionDeclaration> _functions = new();
    private readonly Dictionary<string, RuntimeValue?> _globals = new();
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

        CallUserFunction("main", main, new List<RuntimeValue>());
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
        RuntimeValue value = EvaluateValue(node.Initializer);
        DeclareVariable(node.Name, value);
    }

    /// <summary>
    /// Выполняет инструкции блока.
    /// </summary>
    public void Visit(BlockStatement node)
    {
        CallFrame frame = _frames.Peek();
        frame.Scopes.Push(new Dictionary<string, RuntimeValue>());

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
    /// Кладёт значение int на стек.
    /// </summary>
    public void Visit(IntegerLiteralExpression node)
    {
        _values.Push(new RuntimeValue(node.Value));
    }

    /// <summary>
    /// Кладёт значение float на стек.
    /// </summary>
    public void Visit(FloatLiteralExpression node)
    {
        _values.Push(new RuntimeValue(node.Value));
    }

    /// <summary>
    /// Вычисляет унарную операцию.
    /// </summary>
    public void Visit(UnaryExpression node)
    {
        RuntimeValue operandVal = EvaluateValue(node.Operand);

        if (node.Operator == UnaryOperator.Not)
        {
            if (!operandVal.IsBool)
            {
                throw new ExecutionException("Operator '!' requires bool operand");
            }

            _values.Push(new RuntimeValue(!operandVal.AsBool()));
            return;
        }

        // UnaryOperator.Minus
        if (operandVal.IsInt)
        {
            try
            {
                _values.Push(new RuntimeValue(checked(-operandVal.AsInt())));
            }
            catch (OverflowException)
            {
                throw new ExecutionException("Integer overflow");
            }
        }
        else if (operandVal.IsFloat)
        {
            _values.Push(new RuntimeValue(-operandVal.AsFloat()));
        }
        else
        {
            throw new ExecutionException("Operator '-' requires int or float operand");
        }
    }

    /// <summary>
    /// Вычисляет бинарную операцию над результатами операндов.
    /// </summary>
    public void Visit(BinaryExpression node)
    {
        // Short-circuit для логических операций
        if (node.Operator == BinaryOperator.And)
        {
            RuntimeValue leftVal = EvaluateValue(node.Left);
            if (!leftVal.IsBool)
            {
                throw new ExecutionException("Operator '&' requires bool operands");
            }

            if (!leftVal.AsBool())
            {
                _values.Push(new RuntimeValue(false));
                return;
            }

            RuntimeValue rightVal = EvaluateValue(node.Right);
            if (!rightVal.IsBool)
            {
                throw new ExecutionException("Operator '&' requires bool operands");
            }

            _values.Push(new RuntimeValue(rightVal.AsBool()));
            return;
        }

        if (node.Operator == BinaryOperator.Or)
        {
            RuntimeValue leftVal = EvaluateValue(node.Left);
            if (!leftVal.IsBool)
            {
                throw new ExecutionException("Operator '|' requires bool operands");
            }

            if (leftVal.AsBool())
            {
                _values.Push(new RuntimeValue(true));
                return;
            }

            RuntimeValue rightVal = EvaluateValue(node.Right);
            if (!rightVal.IsBool)
            {
                throw new ExecutionException("Operator '|' requires bool operands");
            }

            _values.Push(new RuntimeValue(rightVal.AsBool()));
            return;
        }

        RuntimeValue rightValFull = EvaluateValue(node.Right);
        RuntimeValue leftValFull = EvaluateValue(node.Left);

        if (leftValFull.IsInt && rightValFull.IsInt)
        {
            int left = leftValFull.AsInt();
            int right = rightValFull.AsInt();

            switch (node.Operator)
            {
                case BinaryOperator.Add:
                    try
                    {
                        _values.Push(new RuntimeValue(checked(left + right)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }

                    break;
                case BinaryOperator.Subtract:
                    try
                    {
                        _values.Push(new RuntimeValue(checked(left - right)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }

                    break;
                case BinaryOperator.Multiply:
                    try
                    {
                        _values.Push(new RuntimeValue(checked(left * right)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }

                    break;
                case BinaryOperator.Divide:
                    if (right == 0)
                    {
                        throw new ExecutionException("Division by zero");
                    }

                    try
                    {
                        _values.Push(new RuntimeValue(checked(left / right)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }

                    break;
                case BinaryOperator.Modulo:
                    if (right == 0)
                    {
                        throw new ExecutionException("Division by zero");
                    }

                    try
                    {
                        _values.Push(new RuntimeValue(checked(left % right)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }

                    break;
                case BinaryOperator.Equal:
                    _values.Push(new RuntimeValue(left == right));
                    break;
                case BinaryOperator.NotEqual:
                    _values.Push(new RuntimeValue(left != right));
                    break;
                case BinaryOperator.Less:
                    _values.Push(new RuntimeValue(left < right));
                    break;
                case BinaryOperator.LessEqual:
                    _values.Push(new RuntimeValue(left <= right));
                    break;
                case BinaryOperator.Greater:
                    _values.Push(new RuntimeValue(left > right));
                    break;
                case BinaryOperator.GreaterEqual:
                    _values.Push(new RuntimeValue(left >= right));
                    break;
                default:
                    throw new ExecutionException("Unknown binary operator");
            }
        }
        else if (leftValFull.IsFloat && rightValFull.IsFloat)
        {
            float left = leftValFull.AsFloat();
            float right = rightValFull.AsFloat();

            switch (node.Operator)
            {
                case BinaryOperator.Add:
                    _values.Push(new RuntimeValue(left + right));
                    break;
                case BinaryOperator.Subtract:
                    _values.Push(new RuntimeValue(left - right));
                    break;
                case BinaryOperator.Multiply:
                    _values.Push(new RuntimeValue(left * right));
                    break;
                case BinaryOperator.Divide:
                    _values.Push(new RuntimeValue(left / right));
                    break;
                case BinaryOperator.Equal:
                    _values.Push(new RuntimeValue(left == right));
                    break;
                case BinaryOperator.NotEqual:
                    _values.Push(new RuntimeValue(left != right));
                    break;
                case BinaryOperator.Less:
                    _values.Push(new RuntimeValue(left < right));
                    break;
                case BinaryOperator.LessEqual:
                    _values.Push(new RuntimeValue(left <= right));
                    break;
                case BinaryOperator.Greater:
                    _values.Push(new RuntimeValue(left > right));
                    break;
                case BinaryOperator.GreaterEqual:
                    _values.Push(new RuntimeValue(left >= right));
                    break;
                default:
                    throw new ExecutionException("Operator not supported for float");
            }
        }
        else
        {
            throw new ExecutionException("Operands must be of the same type");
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
        RuntimeValue value = EvaluateValue(node.Value);
        AssignVariable(node.Name, value);
        _values.Push(value);
    }

    /// <summary>
    /// Вызывает встроенную или пользовательскую функцию.
    /// </summary>
    public void Visit(FunctionCallExpression node)
    {
        foreach (Dictionary<string, RuntimeValue> scope in _frames.Peek().Scopes)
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

            List<RuntimeValue> arguments = EvaluateArguments(node);
            CallUserFunction(node.Name, function, arguments);
        }
        else
        {
            throw new ExecutionException($"Unknown function '{node.Name}'");
        }
    }

    public void Visit(IfStatement node)
    {
        RuntimeValue condVal = EvaluateValue(node.Condition);
        if (!condVal.IsBool)
        {
            throw new ExecutionException("Condition must be bool");
        }

        if (condVal.AsBool())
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
        while (!frame.HasReturned)
        {
            RuntimeValue condVal = EvaluateValue(node.Condition);
            if (!condVal.IsBool)
            {
                throw new ExecutionException("Condition must be bool");
            }

            if (!condVal.AsBool())
            {
                break;
            }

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
        frame.Scopes.Push(new Dictionary<string, RuntimeValue>());
        try
        {
            node.Init?.Accept(this);
            while (!frame.HasReturned)
            {
                if (node.Condition is not null)
                {
                    RuntimeValue condVal = EvaluateValue(node.Condition);
                    if (!condVal.IsBool)
                    {
                        throw new ExecutionException("Condition must be bool");
                    }

                    if (!condVal.AsBool())
                    {
                        break;
                    }
                }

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
        _values.Push(new RuntimeValue(node.Value));
    }

    private void InvokeBuiltin(FunctionCallExpression node)
    {
        BuiltinSignature signature = Builtins.Functions[node.Name];
        int count = node.Arguments.Count;
        if (count < signature.MinArity || count > signature.MaxArity)
        {
            throw new ExecutionException($"Wrong argument count for '{node.Name}'");
        }

        List<RuntimeValue> args = EvaluateArguments(node);

        switch (node.Name)
        {
            case Builtins.Print:
                RuntimeValue arg = args[0];
                if (arg.IsBool)
                {
                    _output.WriteLine(arg.AsBool() ? "true" : "false");
                }
                else if (arg.IsInt)
                {
                    _output.WriteLine(arg.AsInt());
                }
                else if (arg.IsFloat)
                {
                    _output.WriteLine(arg.AsFloat().ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    _output.WriteLine(arg);
                }

                break;

            case Builtins.ReadInt:
                _values.Push(new RuntimeValue(ReadInt()));
                break;

            case Builtins.ReadFloat:
                _values.Push(new RuntimeValue(ReadFloat()));
                break;

            case Builtins.Sqr:
                if (args[0].IsInt)
                {
                    try
                    {
                        int val = args[0].AsInt();
                        _values.Push(new RuntimeValue(checked(val * val)));
                    }
                    catch (OverflowException)
                    {
                        throw new ExecutionException("Integer overflow");
                    }
                }
                else
                {
                    throw new ExecutionException("sqr requires int argument");
                }

                break;

            case Builtins.Min:
            case Builtins.Max:
                if (args[0].IsInt)
                {
                    int result = args[0].AsInt();
                    for (int i = 1; i < args.Count; i++)
                    {
                        if (!args[i].IsInt)
                        {
                            throw new ExecutionException($"{node.Name} requires int arguments");
                        }

                        result = node.Name == Builtins.Min
                            ? Math.Min(result, args[i].AsInt())
                            : Math.Max(result, args[i].AsInt());
                    }

                    _values.Push(new RuntimeValue(result));
                }
                else
                {
                    throw new ExecutionException($"{node.Name} requires int arguments");
                }

                break;

            case Builtins.ToFloat:
                if (!args[0].IsInt)
                {
                    throw new ExecutionException("toFloat requires int argument");
                }

                _values.Push(new RuntimeValue((float)args[0].AsInt()));
                break;

            case Builtins.ToInt:
                if (!args[0].IsFloat)
                {
                    throw new ExecutionException("toInt requires float argument");
                }

                try
                {
                    _values.Push(new RuntimeValue(checked((int)args[0].AsFloat())));
                }
                catch (OverflowException)
                {
                    throw new ExecutionException("Integer overflow");
                }

                break;
        }
    }

    private void CallUserFunction(string name, FunctionDeclaration function, List<RuntimeValue> arguments)
    {
        CallFrame frame = new(function.ReturnsValue, name);
        Dictionary<string, RuntimeValue> parameters = new();
        for (int i = 0; i < function.Parameters.Count; i++)
        {
            string parameter = function.Parameters[i].Name;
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

            _values.Push(frame.ReturnValue!.Value);
        }
    }

    private RuntimeValue EvaluateValue(Expression expression)
    {
        int depth = _values.Count;
        expression.Accept(this);
        if (_values.Count != depth + 1)
        {
            throw new ExecutionException("Expression does not produce a value");
        }

        return _values.Pop();
    }

    private List<RuntimeValue> EvaluateArguments(FunctionCallExpression node)
    {
        List<RuntimeValue> values = new();

        foreach (Expression argument in node.Arguments)
        {
            values.Add(EvaluateValue(argument));
        }

        return values;
    }

    private void DeclareVariable(string name, RuntimeValue value)
    {
        if (Builtins.Names.Contains(name))
        {
            throw new ExecutionException($"Name '{name}' is reserved");
        }

        Dictionary<string, RuntimeValue> scope = _frames.Peek().Scopes.Peek();
        if (scope.ContainsKey(name))
        {
            throw new ExecutionException($"Variable '{name}' is already declared");
        }

        scope[name] = value;
    }

    private RuntimeValue LookupVariable(string name)
    {
        foreach (Dictionary<string, RuntimeValue> scope in _frames.Peek().Scopes)
        {
            if (scope.TryGetValue(name, out RuntimeValue value))
            {
                return value;
            }
        }

        if (_globals.TryGetValue(name, out RuntimeValue? global))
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

    private void AssignVariable(string name, RuntimeValue value)
    {
        foreach (Dictionary<string, RuntimeValue> scope in _frames.Peek().Scopes)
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

    private float ReadFloat()
    {
        string? line = _input.ReadLine();
        if (line is null)
        {
            throw new ExecutionException("Unexpected end of input");
        }

        if (!float.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
        {
            throw new ExecutionException($"Invalid float input: '{line}'");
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

        public Stack<Dictionary<string, RuntimeValue>> Scopes { get; } = new();

        public bool ReturnsValue { get; }

        public string Name { get; }

        public bool HasReturned { get; set; }

        public RuntimeValue? ReturnValue { get; set; }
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