using PaymentCalculator.Model;
using Xunit;

namespace PaymentCalculator.Test;

public class CalculateInvestmentTests
{
    [Fact]
    public void YearsUsePeriodsPerYear()
    {
        var request = CalculateInvestment.CreateRequest(1000m, 100m, 0.06m, LengthUnit.Years, 10, 4).Value;

        Assert.Equal(40, request.NumberOfPeriods);
        Assert.Equal(0.015m, request.RatePerPeriod);
    }

    [Fact]
    public void MonthsAreMonthlyRegardlessOfPeriodsPerYear()
    {
        var request = CalculateInvestment.CreateRequest(1000m, 100m, 0.06m, LengthUnit.Months, 18, 1).Value;

        Assert.Equal(18, request.NumberOfPeriods);
        Assert.Equal(0.005m, request.RatePerPeriod);
    }

    [Theory]
    [InlineData(LengthUnit.Years, 0)]
    [InlineData(LengthUnit.Years, -1)]
    [InlineData(LengthUnit.Months, 0)]
    public void ZeroOrNegativeLengthFailsInsteadOfThrowing(LengthUnit unit, int length)
    {
        var result = CalculateInvestment.CreateRequest(1000m, 100m, 0.06m, unit, length, 12);

        Assert.True(result.IsFailed);
        Assert.Equal("Length", result.Failures.Single().UiHandle);
    }

    [Fact]
    public void OversizedLengthFailsAsOverflow()
    {
        var result = CalculateInvestment.CreateRequest(1000m, 100m, 0.06m, LengthUnit.Years, int.MaxValue, 12);

        Assert.True(result.IsFailed);
        Assert.IsType<InvestmentOverflowFailure>(result.Failures.Single());
        Assert.Equal("Length", result.Failures.Single().UiHandle);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-3)]
    public void ReturnRateOfMinusOneHundredPercentOrLessFailsInsteadOfThrowing(double annualRate)
    {
        var result = CalculateInvestment.CreateRequest(1000m, 100m, (decimal)annualRate, LengthUnit.Years, 10, 12);

        Assert.True(result.IsFailed);
        Assert.Equal("AnnualReturnRate", result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task GrowthTooLargeToRepresentReturnsOverflowFailure()
    {
        var request = CalculateInvestment.CreateRequest(1000m, 100m, 5m, LengthUnit.Months, LengthUnitExtensions.MaxPeriods, 12).Value;
        var handler = new CalculateInvestment.Handler().AddRequestValidator(new CalculateInvestment.RequestValidator());

        var result = await handler.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<InvestmentOverflowFailure>(result.Failures.Single());
        // The balance overflows while compounding, which could be the rate, the length, or the amounts.
        Assert.Null(result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task CalculatesMonthlyGrowth()
    {
        var request = CalculateInvestment.CreateRequest(1000m, 100m, 0.06m, LengthUnit.Months, 120, 12).Value;
        var handler = new CalculateInvestment.Handler().AddRequestValidator(new CalculateInvestment.RequestValidator());

        var result = await handler.Handle(request);

        Assert.Equal(18207.33m, decimal.Round(result.Value.FinalValue, 2));
    }
}
