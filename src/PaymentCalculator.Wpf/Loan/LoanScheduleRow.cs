namespace PaymentCalculator.Wpf;

public class LoanScheduleRow
{
    public required int PeriodNumber { get; init; }
    public required decimal InterestPayment { get; init; }
    public required decimal PrincipalPayment { get; init; }
    public required decimal BalanceLeft { get; init; }

    /// <summary>
    /// Amount to add to this period's payment. Edited in the grid.
    /// </summary>
    public decimal ModificationAmount { get; set; }
}
