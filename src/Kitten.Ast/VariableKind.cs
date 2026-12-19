namespace Kitten.Ast;

/// <summary>
/// Область видимости переменной.
/// </summary>
public enum VariableKind
{
    /// <summary>
    /// Глобальная переменная.
    /// </summary>
    Global,

    /// <summary>
    /// Локальная переменная.
    /// </summary>
    Local,

    /// <summary>
    /// Параметр функции.
    /// </summary>
    Parameter,
}