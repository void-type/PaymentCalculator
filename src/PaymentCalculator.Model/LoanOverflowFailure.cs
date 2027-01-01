using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

/// <summary>
/// The loan can't be calculated because a number it needs is too large to represent.
/// </summary>
public class LoanOverflowFailure(string message, string? uiHandle = null) : Failure(message, uiHandle)
{
    /// <summary>
    /// The length is more than <see cref="LengthUnitExtensions.MaxPeriods"/> periods.
    /// </summary>
    public static LoanOverflowFailure TooManyPeriods() =>
        new($"The loan is too long to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", "Length");

    /// <summary>
    /// The rate compounds to a number too large to represent over this many periods.
    /// </summary>
    public static LoanOverflowFailure RateTooHigh() =>
        new("The interest rate is too high to calculate over this length. Try a lower rate or a shorter length.", "AnnualInterestRate");

    /// <summary>
    /// The amounts are too large to calculate.
    /// </summary>
    public static LoanOverflowFailure TooLarge() =>
        new("The loan is too large to calculate. Try smaller amounts, a lower rate, or a shorter length.");
}
