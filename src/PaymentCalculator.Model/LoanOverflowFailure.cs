using VoidCore.Model.Functional;

namespace PaymentCalculator.Model;

public class LoanOverflowFailure(string? uiHandle = null)
    : Failure($"The loan is too large to calculate. The maximum is {LengthUnitExtensions.MaxPeriods:n0} periods.", uiHandle);
