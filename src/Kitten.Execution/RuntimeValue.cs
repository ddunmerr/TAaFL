namespace Kitten.Execution;

/// <summary>
/// Значение во время выполнения: либо int, либо float, либо bool.
/// </summary>
public readonly struct RuntimeValue
{
    private readonly object _value;

    /// <summary>
    /// Создаёт значение типа int.
    /// </summary>
    public RuntimeValue(int value)
    {
        _value = value;
    }

    /// <summary>
    /// Создаёт значение типа float.
    /// </summary>
    public RuntimeValue(float value)
    {
        _value = value;
    }

    /// <summary>
    /// Создаёт значение типа bool.
    /// </summary>
    public RuntimeValue(bool value)
    {
        _value = value;
    }

    /// <summary>
    /// Проверяет, является ли значение целым числом.
    /// </summary>
    public bool IsInt => _value is int;

    /// <summary>
    /// Проверяет, является ли значение числом с плавающей точкой.
    /// </summary>
    public bool IsFloat => _value is float;

    /// <summary>
    /// Проверяет, является ли значение логическим.
    /// </summary>
    public bool IsBool => _value is bool;

    /// <summary>
    /// Возвращает значение как целое число.
    /// </summary>
    public int AsInt() => (int)_value;

    /// <summary>
    /// Возвращает значение как число с плавающей точкой.
    /// </summary>
    public float AsFloat() => (float)_value;

    /// <summary>
    /// Возвращает значение как логическое.
    /// </summary>
    public bool AsBool() => (bool)_value;
}