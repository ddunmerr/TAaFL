using Kitten.Interpreter;

namespace Kitten.Parsing.IntegrationTests;

/// <summary>
/// Проверяют успешное выполнение программы через CLI.
/// </summary>
public class ProgramExecutionTests
{
    [Theory]
    [MemberData(nameof(GetExecutionData))]
    public void Runs_valid_program(string source, string input, string expectedOutput)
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
            Assert.Equal(0, exitCode);
            Assert.Equal(expectedOutput, NormalizeLineEndings(output.ToString()));
            Assert.Equal("", error.ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static TheoryData<string, string, string> GetExecutionData()
    {
        return new TheoryData<string, string, string>
        {
            {
                "func main() -> void { }",
                "",
                ""
            },
            {
                "func main() -> /* коммент */ void { }",
                "",
                ""
            },
            {
                "func main() -> void { } /* коммент */",
                "",
                ""
            },
            {
                "func main() -> void { print(5); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(10 + 2 * 5); }",
                "",
                "20\n"
            },
            {
                "func main() -> void { print((10 + 2) * 5); }",
                "",
                "60\n"
            },
            {
                "func main() -> void { print(10 - 3 - 2); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(-5); }",
                "",
                "-5\n"
            },
            {
                "func main() -> void { print(-(2 + 3)); }",
                "",
                "-5\n"
            },
            {
                "func main() -> void { print(--5); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(---5); }",
                "",
                "-5\n"
            },
            {
                "func main() -> void { print(20 / 4); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(1); print(2); }",
                "",
                "1\n2\n"
            },
            {
                "func main() -> void { 2 + 3; print(6); }",
                "",
                "6\n"
            },
            {
                "func main() -> void { print(readInt() + 1); }",
                "7\n",
                "8\n"
            },
            {
                "func main() -> void { print(min(3, 7)); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { print(max(3, 7)); }",
                "",
                "7\n"
            },
            {
                "func main() -> void { print(sqr(5)); }",
                "",
                "25\n"
            },
            {
                "func main() -> void { print(sqr(-5)); }",
                "",
                "25\n"
            },
            {
                "func main() -> void { print(min(2, 3) + max(4, 5) * sqr(2)); }",
                "",
                "22\n"
            },
            {
                "func main() -> void { print(10 + 7 * (2 * 3 + 4) + 5 + -5); }",
                "",
                "80\n"
            },
            {
                "func main() -> void { print(10 * -2); }",
                "",
                "-20\n"
            },
            {
                "func main() -> void { print(min(min(1, 2), 3)); }",
                "",
                "1\n"
            },
            {
                "func main() -> void { print(sqr(sqr(2))); }",
                "",
                "16\n"
            },
            {
                "func main() -> void { print(min(5)); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(max(5)); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(min(1, 2, 3)); }",
                "",
                "1\n"
            },
            {
                "func main() -> void { print(max(1, 2, 3)); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { print(min(4, 2, 8, 1, 9)); }",
                "",
                "1\n"
            },
            {
                "func main() -> void { print(max(4, 2, 8, 1, 9)); }",
                "",
                "9\n"
            },
            {
                "func main() -> void { print(max(-1, -5, -3)); }",
                "",
                "-1\n"
            },
            {
                "func main() -> void { print(min(-1, -5, -3)); }",
                "",
                "-5\n"
            },
            {
                "func main() -> void { print(min(max(1, 2), 3, sqr(2))); }",
                "",
                "2\n"
            },
            {
                "func main() -> void { var x: int = 3; print(x + 5); }",
                "",
                "8\n"
            },
            {
                "func main() -> void { var x: int = 1; x = x + 1; print(x); }",
                "",
                "2\n"
            },
            {
                "func main() -> void { var a: int = 0; var b: int = 0; a = b = 7; print(a); print(b); }",
                "",
                "7\n7\n"
            },
            {
                "func f() -> int { return 42; } func main() -> void { print(f()); }",
                "",
                "42\n"
            },
            {
                "func add(a: int, b: int) -> int { return a + b; } func main() -> void { print(add(3, 4)); }",
                "",
                "7\n"
            },
            {
                "func ping() -> void { print(1); } func main() -> void { ping(); }",
                "",
                "1\n"
            },
            {
                "func show(x: int) -> void { print(x); } func main() -> void { show(9); }",
                "",
                "9\n"
            },
            {
                "func main() -> void { print(f()); } func f() -> int { return 5; }",
                "",
                "5\n"
            },
            {
                "func sub(a: int, b: int) -> int { return a - b; } func main() -> void { print(sub(readInt(), readInt())); }",
                "10\n3\n",
                "7\n"
            },
            {
                "func f() -> int { return 1; print(99); } func main() -> void { print(f()); }",
                "",
                "1\n"
            },
            {
                "func f() -> void { print(1); return; print(2); } func main() -> void { f(); }",
                "",
                "1\n"
            },
            {
                "func f(x: int) -> void { var x: int = 9; print(x); } func main() -> void { f(1); }",
                "",
                "9\n"
            },
            {
                "var x: int = 1; func f() -> void { var x: int = 9; } func main() -> void { f(); print(x); }",
                "",
                "1\n"
            },
            {
                "var x: int = 1; func main() -> void { var x: int = 5; print(x); }",
                "",
                "5\n"
            },
            {
                "var c: int = 0; func inc() -> void { c = c + 1; } func main() -> void { inc(); inc(); print(c); }",
                "",
                "2\n"
            },
            {
                "var a: int = 2; var b: int = sqr(a); func main() -> void { print(b); }",
                "",
                "4\n"
            },
            {
                "func foo() -> int { return 10; } func main() -> void { var foo: int = 5; print(foo); }",
                "",
                "5\n"
            },
            {
                "func f(x: int) -> int { var x: int = x + 1; return x; } func main() -> void { print(f(5)); }",
                "",
                "6\n"
            },
        };
    }

    private static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n");
    }
}