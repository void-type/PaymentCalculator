namespace PaymentCalculator.Model;

public enum LengthUnit
{
    Months,
    Years
}

public static class LengthUnitExtensions
{
    /// <summary>
    /// The most periods a schedule can have. This is far past any real loan (100,000 years of monthly payments)
    /// so extreme what-if scenarios still work, but small enough that the calculator can allocate the schedule.
    /// </summary>
    public const int MaxPeriods = 1_200_000;

    /// <summary>
    /// Converts a length and unit into a number of periods and the periods per year used to derive the per-period rate.
    /// Lengths in months are always monthly periods and ignore the given periods per year.
    /// </summary>
    /// <exception cref="OverflowException">The length is more than <see cref="MaxPeriods"/> periods.</exception>
    public static (int NumberOfPeriods, int PeriodsPerYear) ToPeriods(this LengthUnit unit, int length, int periodsPerYear)
    {
        var (numberOfPeriods, ratePeriodsPerYear) = unit == LengthUnit.Months
            ? (length, 12)
            : (checked(length * periodsPerYear), periodsPerYear);

        if (numberOfPeriods > MaxPeriods)
        {
            throw new OverflowException($"A schedule can have at most {MaxPeriods:n0} periods.");
        }

        return (numberOfPeriods, ratePeriodsPerYear);
    }
}
