using Kitten.Ast;
using Kitten.Ast.Statements;
using Kitten.Lexemes;

namespace Kitten.Parsing;

/// <summary>
/// Синтаксический анализатор языка Kitten.
/// Разбирает программу методом рекурсивного спуска и строит AST.
/// Каждое правило грамматики возвращает соответствующий узел дерева.
/// </summary>
public class Parser
{
    private readonly TokenStream _tokens;

    public Parser(string code)
    {
        _tokens = new TokenStream(code);
    }

    /// <summary>
    /// Разбирает программу и строит AST.
    /// Правило:
    ///     program = { declaration }, end_of_file ;
    /// </summary>
    public ProgramNode ParseProgram()
    {
        List<VariableDeclaration> globals = new();
        List<FunctionDeclaration> functions = new();

        while (_tokens.Peek().Type != TokenType.EndOfFile)
        {
            if (_tokens.Peek().Type == TokenType.Var)
            {
                globals.Add(ParseVariableDeclaration());
            }
            else if (_tokens.Peek().Type == TokenType.Func)
            {
                functions.Add(ParseFunctionDeclaration());
            }
            else
            {
                throw new ParseException($"Expected declaration, got {_tokens.Peek()}", _tokens.Peek());
            }
        }

        Match(TokenType.EndOfFile);
        return new ProgramNode(globals, functions);
    }

    /// <summary>
    /// Правило: type = "int" | float | "bool" ;
    /// </summary>
    private SemanticType ParseType()
    {
        if (_tokens.Peek().Type == TokenType.Bool)
        {
            _tokens.Advance();
            return SemanticType.Bool;
        }

        if (_tokens.Peek().Type == TokenType.Float)
        {
            _tokens.Advance();
            return SemanticType.Float;
        }

        Match(TokenType.Int);
        return SemanticType.Int;
    }

    /// <summary>
    /// Правило: variable_declaration = "var", identifier, ":", type, "=", expression, ";" ;
    /// </summary>
    private VariableDeclaration ParseVariableDeclaration()
    {
        Match(TokenType.Var);
        Token name = Match(TokenType.Identifier);
        string nameText = name.Value!.ToString();
        Match(TokenType.Colon);
        SemanticType type = ParseType();
        Match(TokenType.Assign);
        Expression initializer = ParseExpression();
        Match(TokenType.Semicolon);
        return new VariableDeclaration(nameText, type, initializer);
    }

    /// <summary>
    /// Правило: function_declaration = "func", identifier, "(", [ parameter_list ], ")", "->", result_type, block ;
    /// </summary>
    private FunctionDeclaration ParseFunctionDeclaration()
    {
        Match(TokenType.Func);
        Token name = Match(TokenType.Identifier);
        string nameText = name.Value!.ToString();
        Match(TokenType.OpenParenthesis);

        List<Parameter> parameters = new();
        if (_tokens.Peek().Type != TokenType.CloseParenthesis)
        {
            parameters.Add(ParseParameter());
            while (_tokens.Peek().Type == TokenType.Comma)
            {
                _tokens.Advance();
                parameters.Add(ParseParameter());
            }
        }

        Match(TokenType.CloseParenthesis);
        Match(TokenType.Arrow);

        SemanticType resultType;
        if (_tokens.Peek().Type == TokenType.Int)
        {
            _tokens.Advance();
            resultType = SemanticType.Int;
        }
        else if (_tokens.Peek().Type == TokenType.Float)
        {
            _tokens.Advance();
            resultType = SemanticType.Float;
        }
        else if (_tokens.Peek().Type == TokenType.Bool)
        {
            _tokens.Advance();
            resultType = SemanticType.Bool;
        }
        else
        {
            Match(TokenType.Void);
            resultType = SemanticType.Void;
        }

        BlockStatement body = ParseBlock();
        return new FunctionDeclaration(nameText, parameters, resultType, body);
    }

    /// <summary>
    /// Правило: parameter = identifier, ":", "int" ;
    /// </summary>
    private Parameter ParseParameter()
    {
        Token name = Match(TokenType.Identifier);
        Match(TokenType.Colon);
        return new Parameter(name.Value!.ToString(), ParseType());
    }

    /// <summary>
    /// Правило: if_statement = "if", "(", expression, ")", statement, [ "else", statement ].
    /// </summary>
    private IfStatement ParseIf()
    {
        Match(TokenType.If);
        Match(TokenType.OpenParenthesis);
        Expression condition = ParseExpression();
        Match(TokenType.CloseParenthesis);
        Statement thenBranch = ParseStatement();
        Statement? elseBranch = null;
        if (_tokens.Peek().Type == TokenType.Else)
        {
            _tokens.Advance();
            elseBranch = ParseStatement();
        }

        return new IfStatement(condition, thenBranch, elseBranch);
    }

    /// <summary>
    /// Правило: while_statement = "while", "(", expression, ")", statement.
    /// </summary>
    private WhileStatement ParseWhile()
    {
        Match(TokenType.While);
        Match(TokenType.OpenParenthesis);
        Expression condition = ParseExpression();
        Match(TokenType.CloseParenthesis);
        return new WhileStatement(condition, ParseStatement());
    }

    /// <summary>
    /// Правило: for_statement = "for", "(", [for_init], ";", [expression], ";", [for_update], ")", statement.
    /// </summary>
    private ForStatement ParseFor()
    {
        Match(TokenType.For);
        Match(TokenType.OpenParenthesis);
        Statement? init = null;
        if (_tokens.Peek().Type != TokenType.Semicolon)
        {
            if (_tokens.Peek().Type == TokenType.Var)
            {
                init = ParseVariableDeclaration();
            }
            else
            {
                init = new ExpressionStatement(ParseExpression());
                Match(TokenType.Semicolon);
            }
        }
        else
        {
            Match(TokenType.Semicolon);
        }

        Expression? condition = null;
        if (_tokens.Peek().Type != TokenType.Semicolon)
        {
            condition = ParseExpression();
        }

        Match(TokenType.Semicolon);
        Statement? update = null;
        if (_tokens.Peek().Type != TokenType.CloseParenthesis)
        {
            update = new ExpressionStatement(ParseExpression());
        }

        Match(TokenType.CloseParenthesis);
        return new ForStatement(init, condition, update, ParseStatement());
    }

    /// <summary>
    /// Разбирает блок инструкций.
    /// Правило:
    ///     block = "{", { statement }, "}" ;
    /// </summary>
    private BlockStatement ParseBlock()
    {
        Match(TokenType.OpenBrace);
        List<Statement> statements = new();
        while (_tokens.Peek().Type != TokenType.CloseBrace && _tokens.Peek().Type != TokenType.EndOfFile)
        {
            statements.Add(ParseStatement());
        }

        Match(TokenType.CloseBrace);
        return new BlockStatement(statements);
    }

    /// <summary>
    /// Разбирает инструкцию.
    /// Правило:
    ///     statement = variable_declaration | return_statement | expression_statement
    ///         | if_statement | while_statement | for_statement
    ///         | break_statement | continue_statement | block ;
    /// </summary>
    private Statement ParseStatement()
    {
        if (_tokens.Peek().Type == TokenType.Var)
        {
            return ParseVariableDeclaration();
        }

        if (_tokens.Peek().Type == TokenType.Return)
        {
            return ParseReturnStatement();
        }

        if (_tokens.Peek().Type == TokenType.If)
        {
            return ParseIf();
        }

        if (_tokens.Peek().Type == TokenType.While)
        {
            return ParseWhile();
        }

        if (_tokens.Peek().Type == TokenType.For)
        {
            return ParseFor();
        }

        if (_tokens.Peek().Type == TokenType.Break)
        {
            _tokens.Advance();
            Match(TokenType.Semicolon);
            return new BreakStatement();
        }

        if (_tokens.Peek().Type == TokenType.Continue)
        {
            _tokens.Advance();
            Match(TokenType.Semicolon);
            return new ContinueStatement();
        }

        if (_tokens.Peek().Type == TokenType.OpenBrace)
        {
            return ParseBlock();
        }

        return ParseExpressionStatement();
    }

    /// <summary>
    /// Правило: return_statement = "return", [ expression ], ";" ;
    /// </summary>
    private ReturnStatement ParseReturnStatement()
    {
        Match(TokenType.Return);
        Expression? value = null;
        if (_tokens.Peek().Type != TokenType.Semicolon)
        {
            value = ParseExpression();
        }

        Match(TokenType.Semicolon);
        return new ReturnStatement(value);
    }

    /// <summary>
    /// Разбирает выражение как инструкцию. Результат вычисления отбрасывается.
    /// Правило:
    ///     expression_statement = expression, ";" ;
    /// </summary>
    private ExpressionStatement ParseExpressionStatement()
    {
        Expression expression = ParseExpression();
        Match(TokenType.Semicolon);
        return new ExpressionStatement(expression);
    }

    /// <summary>
    /// Разбирает выражение.
    /// Правило:
    ///     expression = assignment_expression ;
    /// </summary>
    private Expression ParseExpression()
    {
        return ParseAssignmentExpression();
    }

    /// <summary>
    /// Правило:     ///     assignment_expression = logical_or_expression, [ "=", assignment_expression ] ;
    /// Левая часть обязана быть именем переменной. Правая ассоциативность.
    /// </summary>
    private Expression ParseAssignmentExpression()
    {
        Expression left = ParseLogicalOr();

        if (_tokens.Peek().Type == TokenType.Assign)
        {
            if (left is not VariableReferenceExpression target)
            {
                throw new ParseException("Invalid assignment target", _tokens.Peek());
            }

            _tokens.Advance();
            Expression value = ParseAssignmentExpression();
            return new AssignmentExpression(target.Name, value);
        }

        return left;
    }

    /// <summary>
    /// Правило: logical_or_expression = logical_and_expression, { "|", logical_and_expression } ;
    /// </summary>
    private Expression ParseLogicalOr()
    {
        Expression left = ParseLogicalAnd();
        while (_tokens.Peek().Type == TokenType.Or)
        {
            _tokens.Advance();
            left = new BinaryExpression(left, BinaryOperator.Or, ParseLogicalAnd());
        }

        return left;
    }

    /// <summary>
    /// Правило: logical_and_expression = equality_expression, { "&", equality_expression } ;
    /// </summary>
    private Expression ParseLogicalAnd()
    {
        Expression left = ParseEquality();
        while (_tokens.Peek().Type == TokenType.And)
        {
            _tokens.Advance();
            left = new BinaryExpression(left, BinaryOperator.And, ParseEquality());
        }

        return left;
    }

    /// <summary>
    /// Правило: equality_expression = relational_expression, { ("==" | "!="), relational_expression } ;
    /// </summary>
    private Expression ParseEquality()
    {
        Expression left = ParseRelational();
        while (_tokens.Peek().Type == TokenType.Equal || _tokens.Peek().Type == TokenType.NotEqual)
        {
            BinaryOperator op = _tokens.Peek().Type == TokenType.Equal ? BinaryOperator.Equal : BinaryOperator.NotEqual;
            _tokens.Advance();
            left = new BinaryExpression(left, op, ParseRelational());
        }

        return left;
    }

    /// <summary>
    /// Правило: relational_expression = additive_expression, { ("<" | "<=" | ">" | ">="), additive_expression } ;
    /// </summary>
    private Expression ParseRelational()
    {
        Expression left = ParseAdditiveExpression();
        while (_tokens.Peek().Type == TokenType.LessThan || _tokens.Peek().Type == TokenType.LessThanOrEqual
               || _tokens.Peek().Type == TokenType.GreaterThan || _tokens.Peek().Type == TokenType.GreaterThanOrEqual)
        {
            TokenType t = _tokens.Peek().Type;
            BinaryOperator op = t == TokenType.LessThan ? BinaryOperator.Less
                : t == TokenType.LessThanOrEqual ? BinaryOperator.LessEqual
                : t == TokenType.GreaterThan ? BinaryOperator.Greater
                : BinaryOperator.GreaterEqual;
            _tokens.Advance();
            left = new BinaryExpression(left, op, ParseAdditiveExpression());
        }

        return left;
    }

    /// <summary>
    /// Разбирает выражение с операторами сложения и вычитания.
    /// Правило:
    ///     additive_expression = multiplicative_expression,
    ///         { ("+" | "-"), multiplicative_expression } ;
    /// </summary>
    private Expression ParseAdditiveExpression()
    {
        Expression left = ParseMultiplicativeExpression();

        while (_tokens.Peek().Type == TokenType.Plus
               || _tokens.Peek().Type == TokenType.Minus)
        {
            Token op = _tokens.Peek();
            _tokens.Advance();

            Expression right = ParseMultiplicativeExpression();

            BinaryOperator operatorKind = op.Type == TokenType.Plus
                ? BinaryOperator.Add
                : BinaryOperator.Subtract;

            left = new BinaryExpression(left, operatorKind, right);
        }

        return left;
    }

    /// <summary>
    /// Разбирает выражение с операторами умножения и деления.
    /// Правило:
    ///     multiplicative_expression = unary_expression,
    ///         { ("*" | "/"), unary_expression } ;
    /// </summary>
    private Expression ParseMultiplicativeExpression()
    {
        Expression left = ParseUnaryExpression();

        while (_tokens.Peek().Type == TokenType.Multiply
               || _tokens.Peek().Type == TokenType.Divide
               || _tokens.Peek().Type == TokenType.Modulo)
        {
            Token op = _tokens.Peek();
            _tokens.Advance();
            Expression right = ParseUnaryExpression();
            BinaryOperator k = op.Type == TokenType.Multiply ? BinaryOperator.Multiply
                : op.Type == TokenType.Divide ? BinaryOperator.Divide
                : BinaryOperator.Modulo;
            left = new BinaryExpression(left, k, right);
        }

        return left;
    }

    /// <summary>
    /// Правило: unary_expression = ("-" | "!"), unary_expression | primary_expression ;
    /// </summary>
    private Expression ParseUnaryExpression()
    {
        if (_tokens.Peek().Type == TokenType.Minus)
        {
            _tokens.Advance();
            Expression operand = ParseUnaryExpression();
            return new UnaryExpression(UnaryOperator.Minus, operand);
        }

        if (_tokens.Peek().Type == TokenType.Not)
        {
            _tokens.Advance();
            Expression operand = ParseUnaryExpression();
            return new UnaryExpression(UnaryOperator.Not, operand);
        }

        return ParsePrimaryExpression();
    }

    /// <summary>
    /// Правило:
    ///     primary_expression = integer_literal | float_literal | boolean_literal,
    ///         | identifier, [call_arguments]
    ///         | "(", expression, ")" ;
    /// </summary>
    private Expression ParsePrimaryExpression()
    {
        Token t = _tokens.Peek();

        if (t.Type == TokenType.IntLiteral)
        {
            _tokens.Advance();
            return new IntegerLiteralExpression(t.Value!.ToInt());
        }

        if (t.Type == TokenType.FloatLiteral)
        {
            _tokens.Advance();
            return new FloatLiteralExpression(t.Value!.ToFloat());
        }

        if (t.Type == TokenType.True || t.Type == TokenType.False)
        {
            _tokens.Advance();
            return new BooleanLiteralExpression(t.Type == TokenType.True);
        }

        if (t.Type == TokenType.OpenParenthesis)
        {
            _tokens.Advance();
            Expression expression = ParseExpression();
            Match(TokenType.CloseParenthesis);
            return expression;
        }

        if (t.Type == TokenType.Identifier)
        {
            _tokens.Advance();
            string name = t.Value!.ToString();

            if (_tokens.Peek().Type == TokenType.OpenParenthesis)
            {
                _tokens.Advance();
                List<Expression> arguments = new();
                if (_tokens.Peek().Type != TokenType.CloseParenthesis)
                {
                    arguments.Add(ParseExpression());
                    while (_tokens.Peek().Type == TokenType.Comma)
                    {
                        _tokens.Advance();
                        arguments.Add(ParseExpression());
                    }
                }

                Match(TokenType.CloseParenthesis);
                return new FunctionCallExpression(name, arguments);
            }

            return new VariableReferenceExpression(name);
        }

        throw new ParseException($"Expected expression, got {t}", t);
    }

    /// <summary>
    /// Читает ожидаемый токен либо бросает исключение, если встречен иной токен.
    /// </summary>
    private Token Match(TokenType expected)
    {
        Token t = _tokens.Peek();

        if (t.Type != expected)
        {
            throw new ParseException($"Expected {expected}, got {t}", t);
        }

        _tokens.Advance();
        return t;
    }
}