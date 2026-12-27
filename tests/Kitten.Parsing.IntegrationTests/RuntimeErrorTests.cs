namespace Kitten.Interpreter.AcceptanceTests;

/// <summary>
/// Проверяют ошибки времени выполнения через CLI.
/// </summary>
public class RuntimeErrorTests
{
    [Theory]
    [MemberData(nameof(GetRuntimeErrorData))]
    public void Stops_on_runtime_error(
        string source,
        string input,
        string expectedOutput,
        string expectedError)
    {
        // Arrange
        string path = Path.GetTempFileName();
        File.WriteAllText(path, source);
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();

        try
        {
            // Act
            int exitCode = Program.Run([path], reader, output, error);

            // Assert
            Assert.Equal(1, exitCode);
            Assert.Equal(expectedOutput, TestHelpers.NormalizeLineEndings(output.ToString()));
            Assert.Equal(expectedError + "\n", TestHelpers.NormalizeLineEndings(error.ToString()));
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static TheoryData<string, string, string, string> GetRuntimeErrorData()
    {
        return new TheoryData<string, string, string, string>
        {
            {
                "func main() -> void { print(10 / 0); }",
                "",
                "",
                "Division by zero"
            },
            {
                "func main() -> void { print(2147483647 + 1); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(-2147483647 - 2); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(2147483647 * 2); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(sqr(2147483647)); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print((-2147483647 - 1) / -1); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(-(-2147483647 - 1)); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(readInt()); }",
                "",
                "",
                "Unexpected end of input"
            },
            {
                "func main() -> void { print(readInt()); }",
                "abc\n",
                "",
                "Invalid integer input: 'abc'"
            },
            {
                "func main() -> void { print(readInt()); }",
                "1.4\n",
                "",
                "Invalid integer input: '1.4'"
            },
            {
                "func main() -> void { print(readInt()); }",
                "1 2 3\n",
                "",
                "Invalid integer input: '1 2 3'"
            },
            {
                "func main() -> void { print(7); print(10 / 0); print(9); }",
                "",
                "7\n",
                "Division by zero"
            },
            {
                "func main() -> void { print(x);}",
                "",
                "",
                "Unknown variable 'x'"
            },
            {
                "func main() -> void { x = 5;}",
                "",
                "",
                "Unknown variable 'x'"
            },
            {
                "func main() -> void { print(foo(1)); }",
                "",
                "",
                "Unknown function 'foo'"
            },
            {
                "func main() -> void {var x: int = 1; var x: int = 2;}",
                "",
                "",
                "Variable 'x' is already declared"
            },
            {
                "func f() -> void {} func f() -> void {} func main() -> void {}",
                "",
                "",
                "Function 'f' is already declared"
            },
            {
                "func f(a: int) -> int { return a; } func main() -> void { print(f(1, 2)); }",
                "",
                "",
                "Wrong argument count for 'f'"
            },
            {
                "func f() -> int { } func main() -> void { print(f()); }",
                "",
                "",
                "Function 'f' must return a value"
            },
            {
                "func f() -> int { return; } func main() -> void { print(f()); }",
                "",
                "",
                "Function 'f' must return a value"
            },
            {
                "func f() -> void { return 1; } func main() -> void { f(); }",
                "",
                "",
                "Void function cannot return a value"
            },
            {
                "func f() -> int { return x; } func main() -> void { var x: int = 5; print(f()); }",
                "",
                "",
                "Unknown variable 'x'"
            },
            {
                "var a: int = b; var b: int = 1; func main() -> void { }",
                "",
                "",
                "Variable 'b' is not initialized"
            },
            {
                "",
                "",
                "",
                "Function 'main' not found"
            },
            {
                "func f() -> void { }",
                "",
                "",
                "Function 'main' not found"
            },
            {
                "func main() -> void { print(sqr()); }",
                "",
                "",
                "Wrong argument count for 'sqr'"
            },
            {
                "func main() -> void { print(sqr(1, 2)); }",
                "",
                "",
                "Wrong argument count for 'sqr'"
            },
            {
                "func main() -> void { print(min()); }",
                "",
                "",
                "Wrong argument count for 'min'"
            },
            {
                "func main() -> void { print(max()); }",
                "",
                "",
                "Wrong argument count for 'max'"
            },
            {
                "func main() -> void { readInt(1); }",
                "",
                "",
                "Wrong argument count for 'readInt'"
            },
            {
                "func main() -> int {}",
                "",
                "",
                "Function 'main' must have no parameters and return void"
            },
            {
                "func readInt() -> int { return 0; } func main() -> void { }",
                "",
                "",
                "Function 'readInt' is already declared"
            },
            {
                "func foo() -> int { return 10; } func main() -> void { print(foo); }",
                "",
                "",
                "'foo' is a function, not a variable"
            },
            {
                "func main() -> void { var foo: int = 5; foo(); }",
                "",
                "",
                "'foo' is a variable, not a function"
            },
            {
                "func foo() -> int { return 10; } var foo: int = 5; func main() -> void { }",
                "",
                "",
                "Name 'foo' is already declared"
            },
            {
                "var foo: int = 5; func foo() -> int { return 10; } func main() -> void { }",
                "",
                "",
                "Name 'foo' is already declared"
            },
            {
                "var print: int = 5; func main() -> void { }",
                "",
                "",
                "Name 'print' is reserved"
            },
            {
                "func main() -> void { var print: int = 5; }",
                "",
                "",
                "Name 'print' is reserved"
            },
            {
                "func f(print: int) -> void { } func main() -> void { f(1); }",
                "",
                "",
                "Name 'print' is reserved"
            },
            {
                "func foo() -> void { } func main() -> void { print(1 + foo()); }",
                "",
                "",
                "Expression does not produce a value"
            },
            {
                "func f() -> void { } func main() -> void { var x: int = f(); }",
                "",
                "",
                "Expression does not produce a value"
            },
            {
                "func main() -> void { print(1 % 0); }",
                "",
                "",
                "Division by zero"
            },
            {
                "func main() -> void { print((-2147483647 - 1) % -1); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(toInt(3000000000.0)); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(toInt(-3000000000.0)); }",
                "",
                "",
                "Integer overflow"
            },
            {
                "func main() -> void { print(readFloat()); }",
                "abc\n",
                "",
                "Invalid float input: 'abc'"
            },
        };
    }
}