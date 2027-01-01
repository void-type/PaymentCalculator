using PaymentCalculator.Model;
using Xunit;

namespace PaymentCalculator.Test;

public class PaymentModificationRangeTests
{
    [Fact]
    public void EveryPeriodForAYear()
    {
        var result = PaymentModificationRange.GetPeriods(1, 12, 1, 360);

        Assert.True(result.IsSuccess);
        Assert.Equal(Enumerable.Range(1, 12), result.Value);
    }

    [Fact]
    public void NoLastPeriodRunsToTheEndOfTheLoan()
    {
        var result = PaymentModificationRange.GetPeriods(350, null, 1, 360);

        Assert.True(result.IsSuccess);
        Assert.Equal(Enumerable.Range(350, 11), result.Value);
    }

    [Fact]
    public void EveryTwelvePeriodsIsOnceAYear()
    {
        var result = PaymentModificationRange.GetPeriods(12, null, 12, 60);

        Assert.True(result.IsSuccess);
        Assert.Equal([12, 24, 36, 48, 60], result.Value);
    }

    [Fact]
    public void LastPeriodPastTheEndStopsAtTheEnd()
    {
        var result = PaymentModificationRange.GetPeriods(1, 500, 1, 12);

        Assert.True(result.IsSuccess);
        Assert.Equal(12, result.Value.Count);
        Assert.Equal(12, result.Value[^1]);
    }

    [Fact]
    public void SinglePeriod()
    {
        var result = PaymentModificationRange.GetPeriods(5, 5, 1, 12);

        Assert.True(result.IsSuccess);
        Assert.Equal([5], result.Value);
    }

    [Fact]
    public void HugeStepDoesNotOverflow()
    {
        var result = PaymentModificationRange.GetPeriods(1, null, int.MaxValue, LengthUnitExtensions.MaxPeriods);

        Assert.True(result.IsSuccess);
        Assert.Equal([1], result.Value);
    }

    [Theory]
    [InlineData(0, null, 1, "RepeatFirstPeriod")]
    [InlineData(13, null, 1, "RepeatFirstPeriod")]
    [InlineData(6, 5, 1, "RepeatLastPeriod")]
    [InlineData(1, null, 0, "RepeatEveryNPeriods")]
    public void InvalidRangeFails(int firstPeriod, int? lastPeriod, int everyNPeriods, string uiHandle)
    {
        var result = PaymentModificationRange.GetPeriods(firstPeriod, lastPeriod, everyNPeriods, 12);

        Assert.True(result.IsFailed);
        Assert.Equal(uiHandle, result.Failures.Single().UiHandle);
    }
}
