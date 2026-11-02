using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

public class InvestmentOverflowFailure : Failure
{
    public InvestmentOverflowFailure(string? uiHandle = null) : base($"The investment is too large to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", uiHandle) { }
}
