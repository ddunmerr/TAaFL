using System.Globalization;

namespace Kitten.Lexemes;

/// <summary>
/// Представляет значение токена — идентификатора или литерала.
/// </summary>
public class TokenValue
{
    private readonly object _value;

    public TokenValue(string value)
    {
        _value = value;
    }

    public TokenValue(int value)
    {
        _value = value;
    }

    public TokenValue(float value)
    {
        _value = value;
    }

    /// <summary>
    /// Возвращает значение токена в виде строки.
    /// </summary>
    /// <remarks>
    ///  Имя метода перекрывает стандартный метод ToString(), поэтому добавлен `override`.
    /// </remarks>
    public override string ToString()
    {
        return _value switch
        {
            string s => s,
            int d => d.ToString(CultureInfo.InvariantCulture),
            float f => f.ToString(CultureInfo.InvariantCulture),
            _ => throw new NotImplementedException(),
        };
    }

    /// <summary>
    /// Возвращает значение токена в виде целого числа.
    /// </summary>
    /// <exception cref="FormatException">
    /// Значение токена не является целым числом.
    /// </exception>
    public int ToInt()
    {
        return _value switch
        {
            int i => i,
            string s => int.Parse(s, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Cannot convert {_value.GetType().Name} to int"),
        };
    }

    /// <summary>
    /// Возвращает значение токена в виде числа с плавающей точкой.
    /// </summary>
    /// <exception cref="FormatException">
    /// Значение токена не является числом с плавающей точкой.
    /// </exception>
    public float ToFloat()
    {
        return _value switch
        {
            float f => f,
            string s => float.Parse(s, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Cannot convert {_value.GetType().Name} to float"),
        };
    }

    /// <summary>
    ///  Проверяет равенство значений токенов. Значения разных типов всегда считаются разными.
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is TokenValue other)
        {
            return _value switch
            {
                string s => other._value is string os && s == os,
                int i => other._value is int oi && i == oi,
                float f => other._value is float of && f == of,
                _ => throw new NotImplementedException(),
            };
        }

        return false;
    }

    /// <summary>
    /// Явное определение стандартной функции GetHashCode.
    /// </summary>
    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }
}