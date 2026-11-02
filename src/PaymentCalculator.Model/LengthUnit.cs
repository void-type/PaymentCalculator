namespace PaymentCalculator.Model;

public enum LengthUnit
{
    Months,
    Years
}

public static class LengthUnitExtensions
{
    /// <summary>
    /// Converts a length and unit into a number of periods and the periods per year used to derive the per-period rate.
    /// Lengths in months are always monthly periods and ignore the given periods per year.
    /// </summary>
    public static (int NumberOfPeriods, int PeriodsPerYear) ToPeriods(this LengthUnit unit, int length, int periodsPerYear)
    {
        if (unit == LengthUnit.Months)
        {
            return (length, 12);
        }

        // Throws OverflowException for oversized input rather than wrapping around to a bogus value.
        return (checked(length * periodsPerYear), periodsPerYear);
    }
}
