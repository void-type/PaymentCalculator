using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

public class InvestmentOverflowFailure(string? uiHandle = null)
    : Failure($"The investment is too large to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", uiHandle);
