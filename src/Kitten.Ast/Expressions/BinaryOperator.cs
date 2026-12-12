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
}