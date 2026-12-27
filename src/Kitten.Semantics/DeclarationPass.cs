using Kitten.Ast;
using Kitten.Ast.Statements;

namespace Kitten.Semantics;

/// <summary>
/// Проход регистрации объявлений: функции, глобальные переменные, main.
/// </summary>
public sealed class DeclarationPass(SemanticContext ctx) : AbstractPass
{
    /// <summary>
    /// Регистрирует символы и проверяет объявления.
    /// </summary>
    public override void Visit(ProgramNode node)
    {
        foreach (FunctionDeclaration f in node.Functions)
        {
            if (Builtins.Names.Contains(f.Name) || ctx.Functions.ContainsKey(f.Name))
            {
                throw Error($"Function '{f.Name}' is already declared");
            }

            List<VariableSymbol> parameters = new();
            foreach (Parameter p in f.Parameters)
            {
                if (Builtins.Names.Contains(p.Name))
                {
                    throw Error($"Name '{p.Name}' is reserved");
                }

                if (parameters.Any(x => x.Name == p.Name))
                {
                    throw Error($"Variable '{p.Name}' is already declared");
                }

                parameters.Add(new VariableSymbol
                {
                    Name = p.Name,
                    Kind = VariableKind.Parameter,
                    Type = p.Type,
                });
            }

            FunctionSymbol sym = new()
            {
                Name = f.Name,
                Parameters = parameters,
                ReturnsValue = f.ReturnsValue,
                IsBuiltin = false,
                ResultType = f.ResultType,
            };
            ctx.Functions[f.Name] = sym;
            f.Symbol = sym;
        }

        foreach (VariableDeclaration g in node.Globals)
        {
            if (Builtins.Names.Contains(g.Name))
            {
                throw Error($"Name '{g.Name}' is reserved");
            }

            if (ctx.Globals.ContainsKey(g.Name))
            {
                throw Error($"Variable '{g.Name}' is already declared");
            }

            if (ctx.Functions.ContainsKey(g.Name))
            {
                throw Error($"Name '{g.Name}' is already declared");
            }

            VariableSymbol sym = new()
            {
                Name = g.Name,
                Kind = VariableKind.Global,
                Type = g.DeclaredType,
            };
            ctx.Globals[g.Name] = sym;
            g.Symbol = sym;
        }

        if (!ctx.Functions.TryGetValue("main", out FunctionSymbol? main))
        {
            throw Error("Function 'main' not found");
        }

        if (main.Parameters.Count != 0 || main.ReturnsValue)
        {
            throw Error("Function 'main' must have no parameters and return void");
        }
    }
}