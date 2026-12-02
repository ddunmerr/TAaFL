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
        MainFunctionDeclaration main = ParseMainFunctionDeclaration();
        Match(TokenType.EndOfFile);
        return new ProgramNode(main);
    }

    /// <summary>
    /// Разбирает объявление функции main.
    /// Правило:
    ///     main_function_declaration = "func", "main", "(", ")", "->", "void", block ;
    /// </summary>
    private MainFunctionDeclaration ParseMainFunctionDeclaration()
    {
        Match(TokenType.Func);
        MatchIdentifier("main");
        Match(TokenType.OpenParenthesis);
        Match(TokenType.CloseParenthesis);
        Match(TokenType.Arrow);
        Match(TokenType.Void);
        BlockStatement body = ParseBlock();
        return new MainFunctionDeclaration(body);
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
    ///     statement = print_statement | expression_statement ;
    /// </summary>
    private Statement ParseStatement()
    {
        if (IsIdentifier(_tokens.Peek(), "print"))
        {
            return ParsePrintStatement();
        }

        return ParseExpressionStatement();
    }

    /// <summary>
    /// Разбирает инструкцию вывода числа.
    /// Правило:
    ///     print_statement = "print", "(", expression, ")", ";" ;
    /// </summary>
    private PrintStatement ParsePrintStatement()
    {
        MatchIdentifier("print");
        Match(TokenType.OpenParenthesis);
        Expression expression = ParseExpression();
        Match(TokenType.CloseParenthesis);
        Match(TokenType.Semicolon);
        return new PrintStatement(expression);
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
    ///     expression = additive_expression ;
    /// </summary>
    private Expression ParseExpression()
    {
        return ParseAdditiveExpression();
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
            return ParseFunctionCall();
        }

        throw new ParseException($"Expected expression, got {t}", t);
    }

    /// <summary>
    /// Разбирает и выполняет вызов встроенной функции.
    /// Правило:
    ///     function_call = read_int_call | min_max_call | sqr_call ;
    /// </summary>
    private FunctionCallExpression ParseFunctionCall()
    {
        Token t = _tokens.Peek();
        string name = t.Value!.ToString();

        switch (name)
        {
            case "readInt":
                {
                    _tokens.Advance();
                    Match(TokenType.OpenParenthesis);
                    Match(TokenType.CloseParenthesis);
                    return new ReadIntCallExpression();
                }

            case "min":
            case "max":
                {
                    _tokens.Advance();
                    Match(TokenType.OpenParenthesis);
                    Expression first = ParseExpression();
                    Match(TokenType.Comma);
                    Expression second = ParseExpression();
                    Match(TokenType.CloseParenthesis);
                    return name == "min"
                        ? new MinCallExpression(first, second)
                        : new MaxCallExpression(first, second);
                }

            case "sqr":
                {
                    _tokens.Advance();
                    Match(TokenType.OpenParenthesis);
                    Expression argument = ParseExpression();
                    Match(TokenType.CloseParenthesis);
                    return new SqrCallExpression(argument);
                }

            default:
                throw new ParseException($"Unknown function '{name}'", t);
        }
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