namespace Kitten.Interpreter.AcceptanceTests;

internal static class TestHelpers
{
    public static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n");
    }
}