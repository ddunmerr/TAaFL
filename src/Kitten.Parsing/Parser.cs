using Kitten.Ast;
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
    /// Разбирает и выполняет программу.
    /// Правило:
    ///     program = main_function_declaration, end_of_file ;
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
    /// Правило: variable_declaration = "var", identifier, ":", "int", "=", expression, ";" ;
    /// </summary>
    private VariableDeclaration ParseVariableDeclaration()
    {
        Match(TokenType.Var);
        Token name = Match(TokenType.Identifier);
        string nameText = name.Value!.ToString();
        Match(TokenType.Colon);
        Match(TokenType.Int);
        Match(TokenType.Assign);
        Expression initializer = ParseExpression();
        Match(TokenType.Semicolon);
        return new VariableDeclaration(nameText, initializer);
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

        List<string> parameters = new();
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

        bool returnsValue;
        if (_tokens.Peek().Type == TokenType.Int)
        {
            _tokens.Advance();
            returnsValue = true;
        }
        else
        {
            Match(TokenType.Void);
            returnsValue = false;
        }

        BlockStatement body = ParseBlock();
        return new FunctionDeclaration(nameText, parameters, returnsValue, body);
    }

    /// <summary>
    /// Правило: parameter = identifier, ":", "int" ;
    /// </summary>
    private string ParseParameter()
    {
        Token name = Match(TokenType.Identifier);
        Match(TokenType.Colon);
        Match(TokenType.Int);
        return name.Value!.ToString();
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
    ///     statement = variable_declaration | return_statement | expression_statement ;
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
    /// Разбирает и вычисляет выражение.
    /// Правило:
    ///     expression = assignment_expression ;
    /// </summary>
    private Expression ParseExpression()
    {
        return ParseAssignmentExpression();
    }

    /// <summary>
    /// Правило: assignment_expression = additive_expression, [ "=", assignment_expression ] ;
    /// Левая часть обязана быть именем переменной. Правая ассоциативность.
    /// </summary>
    private Expression ParseAssignmentExpression()
    {
        Expression left = ParseAdditiveExpression();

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
    /// Разбирает и вычисляет выражение с операторами сложения и вычитания.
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
    /// Разбирает и вычисляет выражение с операторами умножения и деления.
    /// Правило:
    ///     multiplicative_expression = unary_expression,
    ///         { ("*" | "/"), unary_expression } ;
    /// </summary>
    private Expression ParseMultiplicativeExpression()
    {
        Expression left = ParseUnaryExpression();

        while (_tokens.Peek().Type == TokenType.Multiply
               || _tokens.Peek().Type == TokenType.Divide)
        {
            Token op = _tokens.Peek();
            _tokens.Advance();

            Expression right = ParseUnaryExpression();

            BinaryOperator operatorKind = op.Type == TokenType.Multiply
                ? BinaryOperator.Multiply
                : BinaryOperator.Divide;

            left = new BinaryExpression(left, operatorKind, right);
        }

        return left;
    }

    /// <summary>
    /// Разбирает и вычисляет выражение с необязательным унарным минусом.
    /// Правило:
    ///     unary_expression = { "-" }, primary_expression ;
    /// </summary>
    private Expression ParseUnaryExpression()
    {
        if (_tokens.Peek().Type == TokenType.Minus)
        {
            _tokens.Advance();
            Expression operand = ParseUnaryExpression();
            return new UnaryExpression(UnaryOperator.Minus, operand);
        }

        return ParsePrimaryExpression();
    }

    /// <summary>
    /// Разбирает и вычисляет элементарное выражение.
    /// Правило:
    ///     primary_expression = integer_literal
    ///         | function_call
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

    /// <summary>
    /// Читает идентификатор с ожидаемым текстом либо бросает исключение.
    /// </summary>
    private Token MatchIdentifier(string name)
    {
        Token t = _tokens.Peek();

        if (!IsIdentifier(t, name))
        {
            throw new ParseException($"Expected '{name}', got {t}", t);
        }

        _tokens.Advance();
        return t;
    }

    /// <summary>
    /// Проверяет, что токен является идентификатором с указанным текстом.
    /// </summary>
    private static bool IsIdentifier(Token token, string name)
    {
        return token.Type == TokenType.Identifier
            && token.Value?.ToString() == name;
    }
}