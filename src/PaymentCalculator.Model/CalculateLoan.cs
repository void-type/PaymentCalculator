using VoidCore.Finance;
using VoidCore.Model.Events;
using VoidCore.Model.Functional;
using VoidCore.Model.RuleValidator;

namespace PaymentCalculator.Model;

public static class CalculateLoan
{
    public class Handler : EventHandlerSyncAbstract<Request, Response>
    {
        protected override IResult<Response> HandleSync(Request request)
        {
            int numberOfPeriods;
            int periodsPerYear;

            try
            {
                (numberOfPeriods, periodsPerYear) = request.LengthUnit.ToPeriods(request.Length, request.PeriodsPerYear);
            }
            catch (OverflowException)
            {
                return Fail(LoanOverflowFailure.TooManyPeriods());
            }

            try
            {
                var totalPrincipal = request.AssetCost - request.DownPayment;

                var ratePerPeriod = request.AnnualInterestRate == 0 ? 0 : request.AnnualInterestRate / periodsPerYear;

                var amortizationRequest = new AmortizationRequest(totalPrincipal, numberOfPeriods, ratePerPeriod, request.PaymentModifications);

                var amortizationResponse = AmortizationCalculator.Calculate(amortizationRequest);

                var periodsAfterPayoff = CountPeriodsAfterPayoff(totalPrincipal, amortizationResponse.Schedule);

                // Escrow is collected with each payment, so it stops when the loan is paid off.
                var totalEscrowPaid = request.EscrowPerPeriod * (numberOfPeriods - periodsAfterPayoff);

                var response = new Response
                {
                    TotalPrincipal = totalPrincipal,
                    PaymentPerPeriod = amortizationResponse.PaymentPerPeriod + request.EscrowPerPeriod,
                    TotalInterestPaid = amortizationResponse.TotalInterestPaid,
                    TotalEscrowPaid = totalEscrowPaid,
                    // Only what was actually paid, so a balance left by reduced payments isn't counted.
                    TotalPaid = request.DownPayment + amortizationResponse.TotalPaid + totalEscrowPaid,
                    BalanceLeft = amortizationResponse.Schedule[^1].BalanceLeft,
                    PeriodsAfterPayoff = periodsAfterPayoff,
                    Schedule = amortizationResponse.Schedule,
                    Request = request
                };

                return Ok(response);
            }
            catch (ArgumentOutOfRangeException)
            {
                // VoidCore throws this when the rate compounds past what a decimal can hold. The validator already rejects rates of -100% or less.
                return Fail(LoanOverflowFailure.RateTooHigh());
            }
            catch (Exception ex) when (ex is OverflowException or OutOfMemoryException)
            {
                return Fail(LoanOverflowFailure.TooLarge());
            }
            catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OverflowException or ArgumentOutOfRangeException))
            {
                return Fail(LoanOverflowFailure.TooLarge());
            }
        }

        /// <summary>
        /// Counts the periods left in the schedule after the balance reaches zero, which is how many payments extra payments saved.
        /// A period with a missed payment isn't counted, because the balance hasn't been paid off yet.
        /// </summary>
        private static int CountPeriodsAfterPayoff(decimal totalPrincipal, IReadOnlyList<AmortizationPeriod> schedule)
        {
            if (totalPrincipal <= 0)
            {
                return 0;
            }

            for (var i = 0; i < schedule.Count; i++)
            {
                if (schedule[i].BalanceLeft <= 0)
                {
                    return schedule.Count - i - 1;
                }
            }

            return 0;
        }
    }

    public record Request
    {
        public required decimal AssetCost { get; init; }
        public required decimal DownPayment { get; init; }
        public required decimal EscrowPerPeriod { get; init; }
        public required LengthUnit LengthUnit { get; init; }
        public required int Length { get; init; }
        public required int PeriodsPerYear { get; init; }
        public required decimal AnnualInterestRate { get; init; }
        public required List<AmortizationPaymentModification> PaymentModifications { get; init; }
    }

    public record Response
    {
        public required decimal TotalPrincipal { get; init; }
        public required decimal PaymentPerPeriod { get; init; }
        public required decimal TotalInterestPaid { get; init; }
        public required decimal TotalEscrowPaid { get; init; }
        public required decimal TotalPaid { get; init; }

        /// <summary>
        /// The balance still owed after the last period. Only above zero when payments were reduced below the interest due.
        /// </summary>
        public required decimal BalanceLeft { get; init; }

        /// <summary>
        /// The number of periods in the schedule after the loan is paid off.
        /// </summary>
        public required int PeriodsAfterPayoff { get; init; }
        public required IReadOnlyList<AmortizationPeriod> Schedule { get; init; }
        public required Request Request { get; init; }
    }

    public class RequestValidator : RuleValidatorAbstract<Request>
    {
        public RequestValidator()
        {
            CreateRule(r => new Failure("Asset Cost must be positive.", nameof(r.AssetCost)))
                .InvalidWhen(r => r.AssetCost < 0);

            CreateRule(r => new Failure("Down Payment must be less than or equal to the Asset Cost.", nameof(r.DownPayment)))
                .InvalidWhen(r => r.DownPayment > r.AssetCost);

            CreateRule(r => new Failure("Interest Rate must be greater than -100%.", nameof(r.AnnualInterestRate)))
                .InvalidWhen(r => r.AnnualInterestRate <= -1);

            CreateRule(r => new Failure("Escrow per Period must be positive.", nameof(r.EscrowPerPeriod)))
                .InvalidWhen(r => r.EscrowPerPeriod < 0);

            CreateRule(r => new Failure("Length must be greater than zero.", nameof(r.Length)))
                .InvalidWhen(r => r.Length < 1);

            // Periods per year is ignored (and hidden in the UI) when the length is in months.
            CreateRule(r => new Failure("Periods per Year must be greater than zero.", nameof(r.PeriodsPerYear)))
                .InvalidWhen(r => r.LengthUnit == LengthUnit.Years && r.PeriodsPerYear < 1);
        }
    }
}
