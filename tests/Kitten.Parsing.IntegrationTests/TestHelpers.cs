namespace Kitten.Parsing.IntegrationTests;

internal static class TestHelpers
{
    public static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n");
    }
}