using System.Globalization;

namespace PaymentCalculator.BlazorWasm;

/// <summary>
/// Reads and writes the value of a plain number input. Number inputs always use invariant text (a period for the decimal point), whatever the browser's language.
/// </summary>
public static class NumberInput
{
    public static string Format(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A number input sends an empty string when the box is cleared or holds something that isn't a number, which reads as 0.
    /// </summary>
    public static decimal ParseOrZero(string? value)
    {
        return decimal.TryParse(value, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
    }
}
