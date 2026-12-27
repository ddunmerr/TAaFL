namespace Kitten.Ast;

/// <summary>
/// Тип выражения.
/// </summary>
public enum SemanticType
{
    /// <summary>
    /// Целое число.
    /// </summary>
    Int,

    /// <summary>
    /// Число с плавающей точкой
    /// </summary>
    Float,

    /// <summary>
    /// Отсутствие значения.
    /// </summary>
    Void,

    /// <summary>
    /// Булевое значение
    /// </summary>
    Bool,
}