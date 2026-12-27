namespace Kitten.Ast;

/// <summary>
/// Имена встроенных функций языка.
/// </summary>
public static class Builtins
{
    public const string Print = "print";
    public const string ReadInt = "readInt";
    public const string ReadFloat = "readFloat";
    public const string Min = "min";
    public const string Max = "max";
    public const string Sqr = "sqr";
    public const string ToInt = "toInt";
    public const string ToFloat = "toFloat";

    public static readonly IReadOnlyDictionary<string, BuiltinSignature> Functions =
        new Dictionary<string, BuiltinSignature>
        {
            [Print] = new(1, 1),
            [ReadInt] = new(0, 0),
            [ReadFloat] = new(0, 0),
            [Min] = new(1, int.MaxValue),
            [Max] = new(1, int.MaxValue),
            [Sqr] = new(1, 1),
            [ToFloat] = new(1, 1),
            [ToInt] = new(1, 1),
        };

    public static IEnumerable<string> Names => Functions.Keys;
}