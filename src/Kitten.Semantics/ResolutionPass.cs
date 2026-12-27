using Kitten.Ast;
using Kitten.Ast.Statements;

namespace Kitten.Semantics;

/// <summary>
/// Проход разрешения имён: области видимости и ссылки на символы.
/// </summary>
public sealed class ResolutionPass(SemanticContext ctx) : AbstractPass
{
    private readonly Stack<Dictionary<string, VariableSymbol>> _scopes = new();

    /// <summary>
    /// Разрешает инициализаторы глобальных, затем тела функций.
    /// </summary>
    public override void Visit(ProgramNode node)
    {
        foreach (VariableDeclaration g in node.Globals)
        {
            g.Initializer.Accept(this);
        }

        foreach (FunctionDeclaration f in node.Functions)
        {
            f.Accept(this);
        }
    }

    /// <summary>
    /// Открывает область параметров функции.
    /// </summary>
    public override void Visit(FunctionDeclaration node)
    {
        Dictionary<string, VariableSymbol> parameters = node.Symbol!.Parameters.ToDictionary(p => p.Name);
        _scopes.Push(parameters);
        node.Body.Accept(this);
        _scopes.Pop();
    }

    /// <summary>
    /// Открывает вложенную область блока.
    /// </summary>
    public override void Visit(BlockStatement node)
    {
        _scopes.Push(new Dictionary<string, VariableSymbol>());
        base.Visit(node);
        _scopes.Pop();
    }

    /// <summary>
    /// Объявляет локальную переменную после вычисления инициализатора.
    /// </summary>
    public override void Visit(VariableDeclaration node)
    {
        node.Initializer.Accept(this);
        Dictionary<string, VariableSymbol> current = _scopes.Peek();
        if (Builtins.Names.Contains(node.Name))
        {
            throw Error($"Name '{node.Name}' is reserved");
        }

        if (current.ContainsKey(node.Name))
        {
            throw Error($"Variable '{node.Name}' is already declared");
        }

        VariableSymbol sym = new()
        {
            Name = node.Name,
            Kind = VariableKind.Local,
            Type = node.DeclaredType,
        };
        current[node.Name] = sym;
        node.Symbol = sym;
    }

    /// <summary>
    /// Разрешает чтение переменной.
    /// </summary>
    public override void Visit(VariableReferenceExpression node)
    {
        node.Symbol = Lookup(node.Name);
    }

    /// <summary>
    /// Разрешает присваивание.
    /// </summary>
    public override void Visit(AssignmentExpression node)
    {
        node.Value.Accept(this);
        node.Symbol = Lookup(node.Name);
    }

    /// <summary>
    /// Разрешает вызов функции.
    /// </summary>
    public override void Visit(FunctionCallExpression node)
    {
        if (_scopes.Any(s => s.ContainsKey(node.Name)) || ctx.Globals.ContainsKey(node.Name))
        {
            throw Error($"'{node.Name}' is a variable, not a function");
        }

        if (Builtins.Names.Contains(node.Name))
        {
            node.Target = new FunctionSymbol
            {
                Name = node.Name,
                Parameters = new List<VariableSymbol>(),
                ResultType = node.Name switch
                {
                    Builtins.Print => SemanticType.Void,
                    Builtins.ReadFloat => SemanticType.Float,
                    Builtins.ToFloat => SemanticType.Float,
                    Builtins.ToInt => SemanticType.Int,
                    _ => SemanticType.Int,
                },
                ReturnsValue = node.Name != Builtins.Print,
                IsBuiltin = true,
            };
        }
        else if (ctx.Functions.TryGetValue(node.Name, out FunctionSymbol? f))
        {
            node.Target = f;
        }
        else
        {
            throw Error($"Unknown function '{node.Name}'");
        }

        base.Visit(node);
    }

    /// <summary>
    /// Открывает область для инициализатора for.
    /// </summary>
    public override void Visit(ForStatement node)
    {
        _scopes.Push(new Dictionary<string, VariableSymbol>());
        base.Visit(node);
        _scopes.Pop();
    }

    private VariableSymbol Lookup(string name)
    {
        foreach (Dictionary<string, VariableSymbol> scope in _scopes)
        {
            if (scope.TryGetValue(name, out VariableSymbol? v))
            {
                return v;
            }
        }

        if (ctx.Globals.TryGetValue(name, out VariableSymbol? g))
        {
            return g;
        }

        if (ctx.Functions.ContainsKey(name) || Builtins.Names.Contains(name))
        {
            throw Error($"'{name}' is a function, not a variable");
        }

        throw Error($"Unknown variable '{name}'");
    }
}