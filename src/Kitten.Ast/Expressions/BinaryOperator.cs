namespace Kitten.Ast;

/// <summary>
/// Виды бинарных арифметических операторов.
/// </summary>
public enum BinaryOperator
{
    /// <summary>
    /// Сложение.
    /// </summary>
    Add,

    /// <summary>
    /// Вычитание.
    /// </summary>
    Subtract,

    /// <summary>
    /// Умножение.
    /// </summary>
    Multiply,

    /// <summary>
    /// Деление нацело.
    /// </summary>
    Divide,

    /// <summary>
    /// Остаток от деления
    /// </summary>
    Modulo,

    /// <summary>
    /// Логическое ИЛИ.
    /// </summary>
    Or,

    /// <summary>
    /// Логическое И.
    /// </summary>
    And,

    /// <summary>
    /// Равно.
    /// </summary>
    Equal,

    /// <summary>
    /// Не равно
    /// </summary>
    NotEqual,

    /// <summary>
    /// Меньше.
    /// </summary>
    Less,

    /// <summary>
    /// Больше.
    /// </summary>
    Greater,

    /// <summary>
    /// Меньше или равно.
    /// </summary>
    LessEqual,

    /// <summary>
    /// Больше или равно.
    /// </summary>
    GreaterEqual,
}