namespace Kitten.Interpreter.AcceptanceTests;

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
            Assert.Equal(expectedOutput, TestHelpers.NormalizeLineEndings(output.ToString()));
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
            {
                "func main() -> void { if (1 < 2) { print(1); } else { print(0); } }",
                "",
                "1\n"
            },
            {
                "func main() -> void { if (2 < 1) { print(1); } else { print(0); } }",
                "",
                "0\n"
            },
            {
                "func main() -> void { var i: int = 0; while (i < 3) { print(i); i = i + 1; } }",
                "",
                "0\n1\n2\n"
            },
            {
                "func main() -> void { for (var i: int = 0; i < 3; i = i + 1) { print(i); } }",
                "",
                "0\n1\n2\n"
            },
            {
                "func main() -> void { print(1 == 1); print(1 != 1); print(2 <= 2); print(3 > 4); }",
                "",
                "true\nfalse\ntrue\nfalse\n"
            },
            {
                "func main() -> void { print(true & false); print(true | false); print(!true); }",
                "",
                "false\ntrue\nfalse\n"
            },
            {
                "func main() -> void { var i: int = 0; while (true) { i = i + 1; if (i == 3) { break; } } print(i); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { var s: int = 0; for (var i: int = 1; i <= 5; i = i + 1) { if (i == 3) { continue; } s = s + i; } print(s); }",
                "",
                "12\n"
            },
            {
                "func fact(n: int) -> int { if (n <= 1) { return 1; } return n * fact(n - 1); } func main() -> void { print(fact(5)); }",
                "",
                "120\n"
            },
            {
                "func fib(n: int) -> int { if (n < 2) { return n; } return fib(n - 1) + fib(n - 2); } func main() -> void { print(fib(10)); }",
                "",
                "55\n"
            },
            {
                "func main() -> void { var x: bool = true; print(x); }",
                "",
                "true\n"
            },
            {
                "func main() -> void { var x: bool = false; print(x); }",
                "",
                "false\n"
            },
            {
                "func f(x: bool) -> void { print(x); } func main() -> void { f(true); f(false); }",
                "",
                "true\nfalse\n"
            },
            {
                "func sideEffect() -> bool { print(1); return true; } func main() -> void { print(false & sideEffect()); }",
                "",
                "false\n"
            },
            {
                "func sideEffect() -> bool { print(1); return false; } func main() -> void { print(true | sideEffect()); }",
                "",
                "true\n"
            },
            {
                "func sideEffect() -> bool { print(1); return false; } func main() -> void { print(true & sideEffect()); }",
                "",
                "1\nfalse\n"
            },
            {
                "func sideEffect() -> bool { print(1); return true; } func main() -> void { print(false | sideEffect()); }",
                "",
                "1\ntrue\n"
            },
            {
                "func main() -> void { var a: bool = 1 < 2; var b: bool = 3 > 4; print(a & b); print(a | b); print(!a); }",
                "",
                "false\ntrue\nfalse\n"
            },
            {
                "func main() -> void { var x: bool = true; if (x) { print(1); } else { print(0); } }",
                "",
                "1\n"
            },
            {
                "func main() -> void { var i: int = 0; while (i < 3 & i != 2) { print(i); i = i + 1; } }",
                "",
                "0\n1\n"
            },
            {
                "func main() -> void { var b: bool = true; print(b); }",
                "",
                "true\n"
            },
            {
                "func neg(x: bool) -> bool { return !x; } func main() -> void { print(neg(false)); }",
                "",
                "true\n"
            },
            {
                "func main() -> void { print(false & (10 / 0 == 1)); }",
                "",
                "false\n"
            },
            {
                "func main() -> void { print(true | (10 / 0 == 1)); }",
                "",
                "true\n"
            },
            {
                "func main() -> void { print(false & (readInt() == 1)); }",
                "",
                "false\n"
            },
            {
                "func main() -> void { print(true | (readInt() == 1)); }",
                "",
                "true\n"
            },
            {
                "func main() -> void { print(true & (readInt() == 1)); }",
                "1\n",
                "true\n"
            },
            {
                "func main() -> void { print(false | (readInt() == 1)); }",
                "0\n",
                "false\n"
            },
            {
                "func main() -> void { var x: float = 3.14; print(x); }",
                "",
                "3.14\n"
            },
            {
                "func main() -> void { print(1.5 + 2.5); }",
                "",
                "4\n"
            },
            {
                "func main() -> void { print(1.5 * 2.0); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { print(7.0 / 2.0); }",
                "",
                "3.5\n"
            },
            {
                "func main() -> void { print(10.0 - 3.5); }",
                "",
                "6.5\n"
            },
            {
                "func main() -> void { print(toFloat(1) + 2.5); }",
                "",
                "3.5\n"
            },
            {
                "func main() -> void { print(3.0 * 2.0); }",
                "",
                "6\n"
            },
            {
                "func main() -> void { var x: float = toFloat(5); print(x); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(1.5 < 2.0); print(3.0 > 2.5); print(1.0 == 1.0); }",
                "",
                "true\ntrue\ntrue\n"
            },
            {
                "func main() -> void { print(toFloat(5)); }",
                "",
                "5\n"
            },
            {
                "func main() -> void { print(toInt(3.7)); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { print(toInt(3.2)); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { var x: float = readFloat(); print(x); }",
                "2.5\n",
                "2.5\n"
            },
            {
                "func main() -> void { print(1.5 + toFloat(2)); }",
                "",
                "3.5\n"
            },
            {
                "func main() -> void { print(toInt(1.5) + toInt(2.9)); }",
                "",
                "3\n"
            },
            {
                "func main() -> void { if (1.5 < 2.0) { print(1); } else { print(0); } }",
                "",
                "1\n"
            },
            {
                "func main() -> void { var x: float = 0.0; while (x < 3.0) { print(x); x = x + 1.0; } }",
                "",
                "0\n1\n2\n"
            },
            {
                "func main() -> void { for (var i: float = 0.0; i < 3.0; i = i + 0.5) { print(i); } }",
                "",
                "0\n0.5\n1\n1.5\n2\n2.5\n"
            },
            {
                "func add(a: float, b: float) -> float { return a + b; } func main() -> void { print(add(1.5, 2.5)); }",
                "",
                "4\n"
            },
            {
                "func f(x: float) -> int { return toInt(x); } func main() -> void { print(f(7.9)); }",
                "",
                "7\n"
            },
            {
                "func main() -> void { print(7 % 3); }",
                "",
                "1\n"
            },
            {
                "func main() -> void { print(-7 % 3); }",
                "",
                "-1\n"
            },
        };
    }
}