using PaymentCalculator.Model;
using VoidCore.Finance;
using VoidCore.Model.Functional;
using Xunit;

namespace PaymentCalculator.Test;

public class CalculateLoanHandlerTests
{
    private readonly CalculateLoan.Handler _calculator = new();

    [Fact]
    public async Task MediumMortgage()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 350000,
            DownPayment = 10000,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 30,
            PeriodsPerYear = 12,
            AnnualInterestRate = .045m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(1722.73m, 280182.82m, 630182.82m, 30 * 12, response);
        CheckPeriod(452.79m, 1269.94m, 338198.98m, response.Schedule[3]);
        CheckPeriod(1716.29m, 6.44m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task MediumMortgageLengthUnitMonths()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 350000,
            DownPayment = 10000,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = 360,
            PeriodsPerYear = 12,
            AnnualInterestRate = .045m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(1722.73m, 280182.82m, 630182.82m, 30 * 12, response);
        CheckPeriod(452.79m, 1269.94m, 338198.98m, response.Schedule[3]);
        CheckPeriod(1716.29m, 6.44m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task SmallLoanMonthly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 2000m,
            DownPayment = 0m,
            EscrowPerPeriod = 15,
            LengthUnit = LengthUnit.Years,
            Length = 5,
            PeriodsPerYear = 12,
            AnnualInterestRate = .005m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(48.76m, 25.52m, 2925.52m, 5 * 12, response);
        CheckPeriod(32.97m, 0.79m, 1868.22m, response.Schedule[3]);
        CheckPeriod(33.74m, 0.01m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task SmallLoanMonthlyLengthUnitMonths()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 2000m,
            DownPayment = 0m,
            EscrowPerPeriod = 15,
            LengthUnit = LengthUnit.Months,
            Length = 60,
            PeriodsPerYear = 12,
            AnnualInterestRate = .005m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(48.76m, 25.52m, 2925.52m, 5 * 12, response);
        CheckPeriod(32.97m, 0.79m, 1868.22m, response.Schedule[3]);
        CheckPeriod(33.74m, 0.01m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task HugeLoanMonthly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100000m,
            DownPayment = 100000m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 40,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.20m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(16672.64m, 7002867.64m, 8102867.64m, 40 * 12, response);
        CheckPeriod(6.28m, 16666.36m, 999975.50m, response.Schedule[3]);
        CheckPeriod(16399.32m, 273.32m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task HugeLoanQuarterly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100000m,
            DownPayment = 100000m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 40,
            PeriodsPerYear = 4,
            AnnualInterestRate = 0.20m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(50020.36m, 7003258.21m, 8103258.21m, 40 * 4, response);
        CheckPeriod(23.57m, 49996.79m, 999912.23m, response.Schedule[3]);
        CheckPeriod(47638.44m, 2381.92m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task HugeLoanYearly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100000m,
            DownPayment = 100000m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 40,
            PeriodsPerYear = 1,
            AnnualInterestRate = 0.20m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(200136.17m, 7005446.73m, 8105446.73m, 40 * 1, response);
        CheckPeriod(235.30m, 199900.87m, 999269.05m, response.Schedule[3]);
        CheckPeriod(166780.14m, 33356.03m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task NoLoan()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 0m,
            DownPayment = 0m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 40,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.20m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(0.00m, 0.00m, 0.00m, 40 * 12, response);
        CheckPeriod(0.00m, 0.00m, 0.00m, response.Schedule[3]);
        CheckPeriod(0.00m, 0.00m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task PaidLoan()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 10m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 40,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.20m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(0.00m, 0.00m, 10m, 40 * 12, response);
        CheckPeriod(0.00m, 0.00m, 0.00m, response.Schedule[3]);
        CheckPeriod(0.00m, 0.00m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task LongLoanMonthly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 200,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(4.54m, 9810.51m, 10910.51m, 200 * 12, response);
        CheckPeriod(0.00m, 4.54m, 1090.00m, response.Schedule[3]);
        CheckPeriod(4.52m, 0.02m, 0.00m, response.Schedule[response.Schedule.Count - 1]);
    }

    [Fact]
    public async Task LengthUnitMonthsIgnoresPeriodsPerYear()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 350000,
            DownPayment = 10000,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = 360,
            PeriodsPerYear = 4,
            AnnualInterestRate = .045m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        CheckLoan(1722.73m, 280182.82m, 630182.82m, 360, response);
    }

    [Fact]
    public async Task TooLargeLoanReturnsFailure()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = 20000000,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.5m,
            PaymentModifications = []
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<LoanOverflowFailure>(result.Failures.Single());
        Assert.Equal("Length", result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task IntMaxLengthReturnsOverflowFailure()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Years,
            Length = int.MaxValue,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.5m,
            PaymentModifications = []
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<LoanOverflowFailure>(result.Failures.Single());
        Assert.Equal("Length", result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task MonthsLengthOverMaxPeriodsReturnsOverflowFailure()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = LengthUnitExtensions.MaxPeriods + 1,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = []
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<LoanOverflowFailure>(result.Failures.Single());
        Assert.Equal("Length", result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task LengthAtMaxPeriodsCalculates()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = LengthUnitExtensions.MaxPeriods,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0m,
            PaymentModifications = []
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(LengthUnitExtensions.MaxPeriods, result.Value.Schedule.Count);
    }

    [Fact]
    public async Task GrowthTooLargeToRepresentReturnsOverflowFailure()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 10m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = LengthUnitExtensions.MaxPeriods,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.5m,
            PaymentModifications = []
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<LoanOverflowFailure>(result.Failures.Single());
        Assert.Equal("AnnualInterestRate", result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task MissedPaymentCapitalizesInterestAndLeavesBalance()
    {
        var standardPayment = Financial.Payment(0.05m / 12, 12, -1000);

        var request = new CalculateLoan.Request
        {
            AssetCost = 1000m,
            DownPayment = 0,
            EscrowPerPeriod = 10m,
            LengthUnit = LengthUnit.Months,
            Length = 12,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = [new AmortizationPaymentModification(3, -standardPayment)]
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        Assert.Equal(3.49m, decimal.Round(response.Schedule[2].InterestCapitalized, 2));
        Assert.Equal(88.87m, decimal.Round(response.BalanceLeft, 2));
        // Only what was paid counts: 11 payments plus escrow for all 12 periods.
        Assert.Equal(1061.68m, decimal.Round(response.TotalPaid, 2));
        Assert.Equal(0, response.PeriodsAfterPayoff);
    }

    [Fact]
    public async Task ExtraPaymentPaysOffEarly()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1100m,
            DownPayment = 100m,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = 12,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = [new AmortizationPaymentModification(3, 800m)]
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        Assert.Equal(0m, response.BalanceLeft);
        Assert.Equal(9, response.PeriodsAfterPayoff);
        Assert.Equal(1100m + response.TotalInterestPaid, response.TotalPaid);
    }

    [Fact]
    public async Task StandardLoanHasNoPeriodsAfterPayoff()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1000m,
            DownPayment = 0,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = 12,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = []
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        Assert.Equal(0m, response.BalanceLeft);
        Assert.Equal(0, response.PeriodsAfterPayoff);
    }

    [Fact]
    public async Task AmountsTooLargeReturnsOverflowFailure()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1000m,
            DownPayment = 0,
            EscrowPerPeriod = 0,
            LengthUnit = LengthUnit.Months,
            Length = 12,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = [new AmortizationPaymentModification(1, decimal.MaxValue)]
        };

        var result = await _calculator.Handle(request);

        Assert.True(result.IsFailed);
        Assert.IsType<LoanOverflowFailure>(result.Failures.Single());
        Assert.Null(result.Failures.Single().UiHandle);
    }

    [Fact]
    public async Task EscrowStopsWhenTheLoanIsPaidOff()
    {
        var request = new CalculateLoan.Request
        {
            AssetCost = 1000m,
            DownPayment = 0,
            EscrowPerPeriod = 10m,
            LengthUnit = LengthUnit.Months,
            Length = 12,
            PeriodsPerYear = 12,
            AnnualInterestRate = 0.05m,
            PaymentModifications = [new AmortizationPaymentModification(3, 800m)]
        };

        var response = await _calculator.Handle(request).MapAsync(r => r.Value);

        // Paid off in period 3, so escrow is only collected for 3 periods.
        Assert.Equal(9, response.PeriodsAfterPayoff);
        Assert.Equal(30m, response.TotalEscrowPaid);
        Assert.Equal(1000m + response.TotalInterestPaid + 30m, response.TotalPaid);
    }

    private static void CheckLoan(decimal paymentPerPeriod, decimal totalInterestPaid, decimal totalPaid, int numberOfPeriods, CalculateLoan.Response response)
    {
        Assert.Equal(paymentPerPeriod, decimal.Round(response.PaymentPerPeriod, 2));
        Assert.Equal(totalInterestPaid, decimal.Round(response.TotalInterestPaid, 2));
        Assert.Equal(totalPaid, decimal.Round(response.TotalPaid, 2));
        Assert.Equal(numberOfPeriods, response.Schedule.Count);
    }

    private static void CheckPeriod(decimal principalPayment, decimal interestPayment, decimal balanceLeft, AmortizationPeriod actual)
    {
        Assert.Equal(principalPayment, decimal.Round(actual.PrincipalPayment, 2));
        Assert.Equal(interestPayment, decimal.Round(actual.InterestPayment, 2));
        Assert.Equal(balanceLeft, decimal.Round(actual.BalanceLeft, 2));
    }
}
