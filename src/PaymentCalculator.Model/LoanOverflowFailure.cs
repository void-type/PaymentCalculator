using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

public class LoanOverflowFailure : Failure
{
    public LoanOverflowFailure(string? uiHandle = null) : base($"The loan is too large to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", uiHandle) { }
}
