using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

/// <summary>
/// The investment can't be calculated because a number it needs is too large to represent.
/// </summary>
public class InvestmentOverflowFailure(string message, string? uiHandle = null) : Failure(message, uiHandle)
{
    /// <summary>
    /// The length is more than <see cref="LengthUnitExtensions.MaxPeriods"/> periods.
    /// </summary>
    public static InvestmentOverflowFailure TooManyPeriods() =>
        new($"The investment is too long to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", "Length");

    /// <summary>
    /// The rate compounds to a number too large to represent over this many periods.
    /// </summary>
    public static InvestmentOverflowFailure RateTooHigh() =>
        new("The return rate is too high to calculate over this length. Try a lower rate or a shorter length.", "AnnualReturnRate");

    /// <summary>
    /// The amounts are too large to calculate.
    /// </summary>
    public static InvestmentOverflowFailure TooLarge() =>
        new("The investment is too large to calculate. Try smaller amounts, a lower rate, or a shorter length.");
}
