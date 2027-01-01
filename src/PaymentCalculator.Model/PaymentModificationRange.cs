using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

/// <summary>
/// Picks the periods a repeated payment modification applies to, such as an extra payment every month for a year or every year until the end of the loan.
/// </summary>
public static class PaymentModificationRange
{
    /// <summary>
    /// Gets the period numbers from the first period to the last, stepping by the given number of periods.
    /// </summary>
    /// <param name="firstPeriod">The first period to modify, counted from 1.</param>
    /// <param name="lastPeriod">The last period to modify, or null for the end of the loan. A period past the end of the loan stops at the end.</param>
    /// <param name="everyNPeriods">How many periods apart the modifications are. 1 is every period, 12 is once a year for monthly payments.</param>
    /// <param name="numberOfPeriods">The number of periods in the loan.</param>
    public static IResult<IReadOnlyList<int>> GetPeriods(int firstPeriod, int? lastPeriod, int everyNPeriods, int numberOfPeriods)
    {
        if (firstPeriod < 1)
        {
            return Result.Fail<IReadOnlyList<int>>(new Failure("First Period must be at least 1.", "RepeatFirstPeriod"));
        }

        if (firstPeriod > numberOfPeriods)
        {
            return Result.Fail<IReadOnlyList<int>>(new Failure($"First Period must be within the loan's {numberOfPeriods:n0} periods.", "RepeatFirstPeriod"));
        }

        if (lastPeriod < firstPeriod)
        {
            return Result.Fail<IReadOnlyList<int>>(new Failure("Last Period must be the same as or after the First Period.", "RepeatLastPeriod"));
        }

        if (everyNPeriods < 1)
        {
            return Result.Fail<IReadOnlyList<int>>(new Failure("Every must be at least 1 period.", "RepeatEveryNPeriods"));
        }

        var end = Math.Min(lastPeriod ?? numberOfPeriods, numberOfPeriods);

        var periods = new List<int>();

        // Stepping in long keeps the loop from overflowing when the step is near int.MaxValue.
        for (long period = firstPeriod; period <= end; period += everyNPeriods)
        {
            periods.Add((int)period);
        }

        return Result.Ok<IReadOnlyList<int>>(periods);
    }
}
