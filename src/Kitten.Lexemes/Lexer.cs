using System.Globalization;
using System.Text;

namespace Kitten.Lexemes;

/// <summary>
/// Лексический анализатор языка Kitten.
/// Разбирает исходный код посимвольно и возвращает лексемы по одной.
/// </summary>
public class Lexer
{
    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        { "bool", TokenType.Bool },
        { "true", TokenType.True },
        { "false", TokenType.False },
        { "if", TokenType.If },
        { "else", TokenType.Else },
        { "for", TokenType.For },
        { "while", TokenType.While },
        { "func", TokenType.Func },
        { "var", TokenType.Var },
        { "int", TokenType.Int },
        { "float", TokenType.Float },
        { "string", TokenType.String },
        { "return", TokenType.Return },
        { "struct", TokenType.Struct },
        { "void", TokenType.Void },
        { "break", TokenType.Break },
        { "continue", TokenType.Continue },
    };

    private static readonly Dictionary<char, char> Escapes = new()
    {
        { 'n', '\n' },
        { '"', '\"' },
        { '\\', '\\' },
    };

    private readonly TextScanner _scanner;

    public Lexer(string code)
    {
        _scanner = new TextScanner(code);
    }

    public Token ParseToken()
    {
        SkipWhiteSpacesAndComments();

        if (_scanner.IsEnd())
        {
            return new Token(TokenType.EndOfFile);
        }

        char c = _scanner.Peek();
        if (char.IsAsciiLetter(c))
        {
            return ParseIdentifierOrKeyWord();
        }

        if (char.IsAsciiDigit(c))
        {
            return ParseNumberLiteral();
        }

        if (c == '"')
        {
            return ParseStringLiteral();
        }

        switch (c)
        {
            case '+':
                _scanner.Advance();
                return new Token(TokenType.Plus);

            case '-':
                _scanner.Advance();
                if (_scanner.Peek() == '>')
                {
                    _scanner.Advance();
                    return new Token(TokenType.Arrow);
                }

                return new Token(TokenType.Minus);

            case '*':
                _scanner.Advance();
                return new Token(TokenType.Multiply);

            case '/':
                _scanner.Advance();
                return new Token(TokenType.Divide);
            case '%':
                _scanner.Advance();
                return new Token(TokenType.Modulo);
            case '=':
                _scanner.Advance();
                if (_scanner.Peek() == '=')
                {
                    _scanner.Advance();
                    return new Token(TokenType.Equal);
                }

                return new Token(TokenType.Assign);

            case '<':
                _scanner.Advance();
                if (_scanner.Peek() == '=')
                {
                    _scanner.Advance();
                    return new Token(TokenType.LessThanOrEqual);
                }

                return new Token(TokenType.LessThan);

            case '>':
                _scanner.Advance();
                if (_scanner.Peek() == '=')
                {
                    _scanner.Advance();
                    return new Token(TokenType.GreaterThanOrEqual);
                }

                return new Token(TokenType.GreaterThan);

            case '!':
                _scanner.Advance();
                if (_scanner.Peek() == '=')
                {
                    _scanner.Advance();
                    return new Token(TokenType.NotEqual);
                }

                return new Token(TokenType.Not);

            case '&':
                _scanner.Advance();
                return new Token(TokenType.And);

            case '|':
                _scanner.Advance();
                return new Token(TokenType.Or);

            case '.':
                _scanner.Advance();
                return new Token(TokenType.Dot);

            case ',':
                _scanner.Advance();
                return new Token(TokenType.Comma);

            case ':':
                _scanner.Advance();
                return new Token(TokenType.Colon);

            case ';':
                _scanner.Advance();
                return new Token(TokenType.Semicolon);

            case '(':
                _scanner.Advance();
                return new Token(TokenType.OpenParenthesis);

            case ')':
                _scanner.Advance();
                return new Token(TokenType.CloseParenthesis);

            case '[':
                _scanner.Advance();
                return new Token(TokenType.OpenBracket);

            case ']':
                _scanner.Advance();
                return new Token(TokenType.CloseBracket);

            case '{':
                _scanner.Advance();
                return new Token(TokenType.OpenBrace);

            case '}':
                _scanner.Advance();
                return new Token(TokenType.CloseBrace);
        }

        _scanner.Advance();
        return new Token(TokenType.Error, c.ToString());
    }

    /// <summary>
    /// Разбирает литерал числа (int или float).
    /// Float: целая часть (без ведущих нулей), '.', хотя бы одна цифра дробной части.
    /// Int: цифры без ведущих нулей (кроме одиночного '0').
    /// Возвращает Error при нарушении формата или переполнении.
    /// </summary>
    private Token ParseNumberLiteral()
    {
        StringBuilder sb = new();
        for (char ch = _scanner.Peek(); char.IsAsciiDigit(ch); ch = _scanner.Peek())
        {
            sb.Append(ch);
            _scanner.Advance();
        }

        string intPart = sb.ToString();

        // Проверяем, начинается ли float (точка + хотя бы одна цифра)
        if (_scanner.Peek() == '.' && char.IsAsciiDigit(_scanner.Peek(1)))
        {
            sb.Append('.');
            _scanner.Advance();
            for (char ch = _scanner.Peek(); char.IsAsciiDigit(ch); ch = _scanner.Peek())
            {
                sb.Append(ch);
                _scanner.Advance();
            }

            string floatStr = sb.ToString();
            if (intPart.Length > 1 && intPart[0] == '0')
            {
                return new Token(TokenType.Error, floatStr);
            }

            if (float.TryParse(floatStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                if (float.IsInfinity(value) || float.IsNaN(value))
                {
                    return new Token(TokenType.Error, floatStr);
                }

                return new Token(TokenType.FloatLiteral, value);
            }

            return new Token(TokenType.Error, floatStr);
        }

        // Иначе int
        if (intPart.Length > 1 && intPart[0] == '0')
        {
            return new Token(TokenType.Error, intPart);
        }

        if (int.TryParse(intPart, CultureInfo.InvariantCulture, out int intValue))
        {
            return new Token(TokenType.IntLiteral, intValue);
        }

        return new Token(TokenType.Error, intPart);
    }

    /// <summary>
    /// Разбирает литерал строки.
    /// Возвращает лексему Error, если:
    ///   1) встречает неизвестную escape-последовательность
    ///   2) у строки нет закрывающей кавычки
    /// </summary>
    private Token ParseStringLiteral()
    {
        StringBuilder valueBuilder = new();
        bool hasError = false;

        // Пропускаем открывающую кавычку.
        _scanner.Advance();

        for (char c = _scanner.Peek(); c != '"'; c = _scanner.Peek())
        {
            if (_scanner.IsEnd())
            {
                return new Token(TokenType.Error, valueBuilder.ToString());
            }

            if (c == '\\')
            {
                if (!DecodeEscapeSequence(valueBuilder))
                {
                    hasError = true;
                    valueBuilder.Append('\\');
                }
            }
            else
            {
                valueBuilder.Append(c);
                _scanner.Advance();
            }
        }

        // Пропускаем закрывающую кавычку.
        _scanner.Advance();

        if (hasError)
        {
            return new Token(TokenType.Error, valueBuilder.ToString());
        }

        return new Token(TokenType.StringLiteral, valueBuilder.ToString());
    }

    private bool DecodeEscapeSequence(StringBuilder valueBuilder)
    {
        // Предполагаем, что первый символ — обратный слеш "\".
        _scanner.Advance();

        char ch1 = _scanner.Peek();

        // Разбор простой escape-последовательности.
        if (Escapes.TryGetValue(ch1, out char unescaped1))
        {
            _scanner.Advance();
            valueBuilder.Append(unescaped1);
            return true;
        }

        return false;
    }

    /// <summary>
    ///  Распознаёт идентификаторы.
    ///  Правила:
    ///     identifier = letter, { letter | digit | "_" } ;
    ///     letter = a..z | A..Z ;
    ///     digit = 0..9 ;
    /// </summary>
    private Token ParseIdentifierOrKeyWord()
    {
        string value = _scanner.Peek().ToString();
        _scanner.Advance();

        for (char c = _scanner.Peek(); char.IsAsciiLetter(c) || c == '_' || char.IsAsciiDigit(c); c = _scanner.Peek())
        {
            value += c;
            _scanner.Advance();
        }

        // Проверяем на совпадение с ключевым словом (с учётом регистра).
        if (Keywords.TryGetValue(value, out TokenType type))
        {
            return new Token(type);
        }

        // Возвращаем токен идентификатора.
        return new Token(TokenType.Identifier, value);
    }

    /// <summary>
    /// Пропускает пробельные символы и комментарии, пока не встретит лексему.
    /// </summary>
    private void SkipWhiteSpacesAndComments()
    {
        do
        {
            SkipWhiteSpaces();
        }
        while (SkipComment());
    }

    /// <summary>
    ///  Пропускает пробельные символы, пока не встретит иной символ.
    /// </summary>
    private void SkipWhiteSpaces()
    {
        while (IsWhiteSpace(_scanner.Peek()))
        {
            _scanner.Advance();
        }
    }

    /// <summary>
    /// Проверяет, является ли символ пробельным согласно спецификации языка:
    /// пробел, горизонтальная табуляция, перевод строки, возврат каретки, form feed.
    /// </summary>
    private static bool IsWhiteSpace(char c)
    {
        return c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '\f';
    }

    /// <summary>
    /// Пропускает комментарии.
    /// </summary>
    private bool SkipComment()
    {
        /* блочный */
        if (_scanner.Peek() == '/' && _scanner.Peek(1) == '*')
        {
            _scanner.Advance(); // Пропускаем '/'.
            _scanner.Advance(); // Пропускаем '*'.

            while (!_scanner.IsEnd())
            {
                if (_scanner.Peek() == '*' && _scanner.Peek(1) == '/')
                {
                    // Встретили конец комментария.
                    break;
                }

                // Пропускаем вложенный комментарий либо один последующий символ.
                if (!SkipComment())
                {
                    _scanner.Advance();
                }
            }

            _scanner.Advance(); // Пропускаем '*'.
            _scanner.Advance(); // Пропускаем '/'.
            return true;
        }

        // однострочный
        if (_scanner.Peek() == '/' && _scanner.Peek(1) == '/')
        {
            _scanner.Advance(); // Пропускаем первый '/'.
            _scanner.Advance(); // Пропускаем второй '/'.

            while (!_scanner.IsEnd() &&
                   _scanner.Peek() != '\n' &&
                   _scanner.Peek() != '\r')
            {
                _scanner.Advance();
            }

            return true;
        }

        return false;
    }
}