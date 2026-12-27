namespace Kitten.Interpreter.AcceptanceTests;

public class SemanticErrorTests
{
    [Theory]
    [MemberData(nameof(GetSemanticErrorData))]
    public void Rejects_semantically_invalid_program(string source, string expectedError)
    {
        string path = Path.GetTempFileName();
        File.WriteAllText(path, source);
        using StringReader reader = new("");
        using StringWriter output = new();
        using StringWriter error = new();
        try
        {
            int exitCode = Program.Run([path], reader, output, error);
            Assert.Equal(1, exitCode);
            Assert.Equal("", output.ToString());
            Assert.Equal(expectedError + "\n", TestHelpers.NormalizeLineEndings(error.ToString()));
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static TheoryData<string, string> GetSemanticErrorData()
    {
        return new TheoryData<string, string>
        {
            {
                "func main() -> void { print(x); }",
                "Unknown variable 'x'"
            },
            {
                "func main() -> void { x = 5; }",
                "Unknown variable 'x'"
            },
            {
                "func main() -> void { var x: int = 1; var x: int = 2; }",
                "Variable 'x' is already declared"
            },
            {
                "func f() -> void {} func f() -> void {} func main() -> void {}",
                "Function 'f' is already declared"
            },
            {
                "func f(a: int, a: int) -> void {} func main() -> void {}",
                "Variable 'a' is already declared"
            },
            {
                "var print: int = 5; func main() -> void {}",
                "Name 'print' is reserved"
            },
            {
                "func main() -> void { var print: int = 5; }",
                "Name 'print' is reserved"
            },
            {
                "func f(print: int) -> void {} func main() -> void {}",
                "Name 'print' is reserved"
            },
            {
                "func foo() -> int { return 1; } var foo: int = 5; func main() -> void {}",
                "Name 'foo' is already declared"
            },
            {
                "func main() -> void { print(foo(1)); }",
                "Unknown function 'foo'"
            },
            {
                "func main() -> void { var foo: int = 5; foo(); }",
                "'foo' is a variable, not a function"
            },
            {
                "func foo() -> int { return 1; } func main() -> void { print(foo); }",
                "'foo' is a function, not a variable"
            },
            {
                "func f(a: int) -> void {} func main() -> void { f(1, 2); }",
                "Wrong argument count for 'f'"
            },
            {
                "func main() -> void { print(sqr(1, 2)); }",
                "Wrong argument count for 'sqr'"
            },
            {
                "func main() -> void { print(min()); }",
                "Wrong argument count for 'min'"
            },
            {
                "",
                "Function 'main' not found"
            },
            {
                "func main() -> int { return 0; }",
                "Function 'main' must have no parameters and return void"
            },
            {
                "func f() -> int {} func main() -> void { print(f()); }",
                "Function 'f' must return a value"
            },
            {
                "func f() -> void { return 1; } func main() -> void { f(); }",
                "Void function cannot return a value"
            },
            {
                "func f() -> void {} func main() -> void { var x: int = f(); }",
                "Expression does not produce a value"
            },
            {
                "func f() -> void {} func main() -> void { print(1 + f()); }",
                "Expression does not produce a value"
            },
            {
                "func main() -> void { var x: int = print(5); }",
                "Expression does not produce a value"
            },
            {
                "func main() -> void { if (1) { print(1); } }",
                "Condition must be bool"
            },
            {
                "func main() -> void { while (1) { } }",
                "Condition must be bool"
            },
            {
                "func main() -> void { for (var i: int = 0; i; i = i + 1) { } }",
                "Condition must be bool"
            },
            {
                "func main() -> void { break; }",
                "'break' outside of loop"
            },
            {
                "func main() -> void { continue; }",
                "'continue' outside of loop"
            },
            {
                "func main() -> void { print(1 + true); }",
                "Operator '+' requires operands of the same type"
            },
            {
                "func main() -> void { print(true < false); }",
                "Operator '<' requires int or float operands"
            },
            {
                "func main() -> void { print(!1); }",
                "Operator '!' requires bool operand"
            },
            {
                "func main() -> void { var x: int = true; }",
                "Type mismatch: bool cannot be assigned to int"
            },
            {
                "func main() -> void { var x: bool = 1; }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func main() -> void { var x: int = 0; var y: bool = x; }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func main() -> void { var x: bool = true; var y: int = x; }",
                "Type mismatch: bool cannot be assigned to int"
            },
            {
                "func main() -> void { print(true + false); }",
                "Operator '+' requires int or float operands"
            },
            {
                "func main() -> void { print(1 & 2); }",
                "Operator '&' requires bool operands"
            },
            {
                "func f(x: bool) -> void { print(x); } func main() -> void { f(1); }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func f(x: int) -> void { print(x); } func main() -> void { f(true); }",
                "Type mismatch: bool cannot be assigned to int"
            },
            {
                "func main() -> void { var b: bool = 1; }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func f(b: bool) -> void {} func main() -> void { f(1); }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func f() -> int { return true; } func main() -> void { print(f()); }",
                "Type mismatch: bool cannot be assigned to int"
            },
            {
                "func main() -> void { var b: bool = true; b = 1; }",
                "Type mismatch: int cannot be assigned to bool"
            },
            {
                "func main() -> void { print(1 + 2.5); }",
                "Operator '+' requires operands of the same type"
            },
            {
                "func main() -> void { var x: float = 5; }",
                "Type mismatch: int cannot be assigned to float"
            },
            {
                "func main() -> void { print(1 < 2.5); }",
                "Operator '<' requires operands of the same type"
            },
            {
                "func main() -> void { print(1.5 % 2.0); }",
                "Operator '%' requires int operands"
            },
        };
    }
}