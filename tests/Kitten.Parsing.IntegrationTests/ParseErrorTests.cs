using Kitten.Parsing;

namespace Kitten.Interpreter.AcceptanceTests;

/// <summary>
/// Проверяют выброс исключений при разборе.
/// </summary>
public class ParseErrorTests
{
    [Theory]
    [MemberData(nameof(GetParseErrorData))]
    public void Rejects_invalid_program(string source, string expectedMessage)
    {
        // Arrange
        using StringReader reader = new("");
        using StringWriter writer = new();
        Parser parser = new(source);

        // Act
        ParseException exception = Assert.Throws<ParseException>(() => parser.ParseProgram());

        // Assert
        Assert.Equal(expectedMessage, exception.Message);
    }

    public static TheoryData<string, string> GetParseErrorData()
    {
        return new TheoryData<string, string>
        {
            {
                "func main() -> void { print(1);",
                "Expected CloseBrace, got EndOfFile"
            },
            {
                "func main() -> void { } extra",
                "Expected declaration, got Identifier (extra)"
            },
            {
                "func main() -> void { print(1) }",
                "Expected Semicolon, got CloseBrace"
            },
            {
                "func main() -> void { print(1 + ); }",
                "Expected expression, got CloseParenthesis"
            },
            {
                "func main() -> void { print(\"abc\"); }",
                "Expected expression, got StringLiteral (abc)"
            },
            {
                "func main() -> void { print(min(1, 2,)); }",
                "Expected expression, got CloseParenthesis"
            },
            {
                "func main() -> void { var x: int; }",
                "Expected Assign, got Semicolon"
            },
            {
                "func main() -> void { var x = 5; }",
                "Expected Colon, got Assign"
            },
            {
                "func main() -> void { 1 = 5; }",
                "Invalid assignment target"
            },
        };
    }
}