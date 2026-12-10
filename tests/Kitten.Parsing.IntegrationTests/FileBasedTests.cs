using Kitten.Interpreter;

namespace Kitten.Parsing.IntegrationTests;

/// <summary>
/// Сканирует каталог Programs/ и запускает все .kit файлы,
/// сравнивая вывод с .stdout и используя ввод из .stdin.
/// </summary>
public class FileBasedTests
{
    [Theory]
    [MemberData(nameof(GetProgramFiles))]
    public void Runs_program_from_file(string kitPath, string input, string expectedOutput)
    {
        // Arrange
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();

        // Act
        int exitCode = Program.Run([kitPath], reader, output, error);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal("", error.ToString());

        string normalizedActual = NormalizeLineEndings(output.ToString());
        string normalizedExpected = NormalizeLineEndings(expectedOutput);

        Assert.Equal(normalizedExpected, normalizedActual);
    }

    /// <summary>
    /// Сканирует каталог Programs/ и возвращает тройки (путь к .kit, ввод из .stdin, ожидаемый вывод из .stdout).
    /// </summary>
    public static TheoryData<string, string, string> GetProgramFiles()
    {
        TheoryData<string, string, string> data = new();

        // Путь к каталогу Programs относительно расположения тестового проекта
        string programsDir = Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "Programs");

        // Нормализуем путь
        programsDir = Path.GetFullPath(programsDir);

        if (!Directory.Exists(programsDir))
        {
            return data;
        }

        foreach (string kitFile in Directory.GetFiles(programsDir, "*.kit"))
        {
            string stdinFile = Path.ChangeExtension(kitFile, ".stdin");
            string stdoutFile = Path.ChangeExtension(kitFile, ".stdout");

            string input = File.Exists(stdinFile)
                ? File.ReadAllText(stdinFile)
                : "";

            string expectedOutput = File.Exists(stdoutFile)
                ? File.ReadAllText(stdoutFile)
                : "";

            data.Add(kitFile, input, expectedOutput);
        }

        return data;
    }

    private static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n");
    }
}