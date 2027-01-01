namespace PaymentCalculator.Wpf;

public class LoanScheduleRow
{
    public required int PeriodNumber { get; init; }
    public required decimal InterestPayment { get; init; }
    public required decimal PrincipalPayment { get; init; }

    /// <summary>
    /// Interest the payment didn't cover, added to the balance.
    /// </summary>
    public required decimal InterestCapitalized { get; init; }
    public required decimal BalanceLeft { get; init; }

    /// <summary>
    /// Amount to add to this period's payment. Negative pays less. Edited in the grid.
    /// </summary>
    public decimal ModificationAmount { get; set; }
}
