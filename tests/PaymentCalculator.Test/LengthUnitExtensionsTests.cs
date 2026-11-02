using PaymentCalculator.Model;
using Xunit;

namespace PaymentCalculator.Test;

public class LengthUnitExtensionsTests
{
    [Theory]
    [InlineData(30, 12, 360, 12)]
    [InlineData(30, 4, 120, 4)]
    [InlineData(30, 1, 30, 1)]
    public void YearsMultipliesByPeriodsPerYear(int length, int periodsPerYear, int expectedPeriods, int expectedPeriodsPerYear)
    {
        var result = LengthUnit.Years.ToPeriods(length, periodsPerYear);

        Assert.Equal((expectedPeriods, expectedPeriodsPerYear), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(12)]
    public void MonthsAreAlwaysMonthlyPeriods(int periodsPerYear)
    {
        var result = LengthUnit.Months.ToPeriods(18, periodsPerYear);

        Assert.Equal((18, 12), result);
    }

    [Fact]
    public void LengthAtMaxPeriodsIsAllowedAndOneOverThrows()
    {
        Assert.Equal((LengthUnitExtensions.MaxPeriods, 12), LengthUnit.Months.ToPeriods(LengthUnitExtensions.MaxPeriods, 12));
        Assert.Throws<OverflowException>(() => LengthUnit.Months.ToPeriods(LengthUnitExtensions.MaxPeriods + 1, 12));
        Assert.Throws<OverflowException>(() => LengthUnit.Years.ToPeriods(LengthUnitExtensions.MaxPeriods, 2));
    }

    [Fact]
    public void YearsThrowsInsteadOfWrappingOnOverflow()
    {
        Assert.Throws<OverflowException>(() => LengthUnit.Years.ToPeriods(int.MaxValue, 12));
    }
}
