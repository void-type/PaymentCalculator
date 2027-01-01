using VoidCore.Finance;
using VoidCore.Model.Events;
using VoidCore.Model.Functional;
using VoidCore.Model.RuleValidator;

namespace PaymentCalculator.Model;

public static class CalculateInvestment
{
    /// <summary>
    /// Builds an investment request from user-facing inputs. The InvestmentRequest constructor throws for lengths under one period and for rates of -100% or less, so those are reported as failures here.
    /// </summary>
    /// <param name="initialInvestment">The amount invested at the start.</param>
    /// <param name="periodicContribution">The amount added each period.</param>
    /// <param name="annualReturnRate">The annual return as a fraction (0.06 for 6%).</param>
    /// <param name="lengthUnit">Whether the length is in months or years.</param>
    /// <param name="length">How long to invest, in the length unit.</param>
    /// <param name="periodsPerYear">How many contributions a year. Ignored when the length is in months.</param>
    /// <param name="contributionModifications">Changes to the contribution for specific periods. A contribution below zero is a withdrawal, which stops at a zero balance.</param>
    public static IResult<InvestmentRequest> CreateRequest(
        decimal initialInvestment,
        decimal periodicContribution,
        decimal annualReturnRate,
        LengthUnit lengthUnit,
        int length,
        int periodsPerYear,
        IEnumerable<InvestmentContributionModification>? contributionModifications = null)
    {
        if (lengthUnit == LengthUnit.Years && periodsPerYear < 1)
        {
            return Result.Fail<InvestmentRequest>(new Failure("Periods per Year must be greater than zero.", "PeriodsPerYear"));
        }

        if (annualReturnRate <= -1)
        {
            return Result.Fail<InvestmentRequest>(new Failure("Annual Return Rate must be greater than -100%.", "AnnualReturnRate"));
        }

        int numberOfPeriods;
        int ratePeriodsPerYear;

        try
        {
            (numberOfPeriods, ratePeriodsPerYear) = lengthUnit.ToPeriods(length, periodsPerYear);
        }
        catch (OverflowException)
        {
            return Result.Fail<InvestmentRequest>(InvestmentOverflowFailure.TooManyPeriods());
        }

        if (numberOfPeriods < 1)
        {
            return Result.Fail<InvestmentRequest>(new Failure("Length must be greater than zero.", "Length"));
        }

        return Result.Ok(new InvestmentRequest(
            initialInvestment,
            periodicContribution,
            numberOfPeriods,
            annualReturnRate / ratePeriodsPerYear,
            contributionModifications));
    }

    public class Handler : EventHandlerSyncAbstract<InvestmentRequest, InvestmentResponse>
    {
        protected override IResult<InvestmentResponse> HandleSync(InvestmentRequest request)
        {
            try
            {
                var response = InvestmentCalculator.Calculate(request);

                return Ok(response);
            }
            catch (ArgumentOutOfRangeException)
            {
                // VoidCore throws this when the rate compounds past what a decimal can hold. CreateRequest already rejects rates of -100% or less.
                return Fail(InvestmentOverflowFailure.RateTooHigh());
            }
            catch (Exception ex) when (ex is OverflowException or OutOfMemoryException)
            {
                return Fail(InvestmentOverflowFailure.TooLarge());
            }
            catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OverflowException or ArgumentOutOfRangeException))
            {
                return Fail(InvestmentOverflowFailure.TooLarge());
            }
        }
    }

    public class RequestValidator : RuleValidatorAbstract<InvestmentRequest>
    {
        public RequestValidator()
        {
            CreateRule(r => new Failure("Initial Investment must be positive.", nameof(r.InitialInvestment)))
                .InvalidWhen(r => r.InitialInvestment < 0);

            CreateRule(r => new Failure("Periodic Contribution must be positive.", nameof(r.PeriodicContribution)))
                .InvalidWhen(r => r.PeriodicContribution < 0);

            CreateRule(r => new Failure("Number of Periods must be greater than zero.", nameof(r.NumberOfPeriods)))
                .InvalidWhen(r => r.NumberOfPeriods < 1);
        }
    }
}
