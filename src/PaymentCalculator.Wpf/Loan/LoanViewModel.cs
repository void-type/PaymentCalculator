using PaymentCalculator.Model;

namespace PaymentCalculator.Wpf;

public class LoanViewModel : ViewModelBase
{
    private decimal _assetCost;
    private decimal _annualInterestRate;
    private decimal _downPayment;
    private decimal _escrowPerPeriod;
    private PeriodType _selectedPeriodType = PeriodType.Monthly;
    private int _length = 30;
    private LengthUnit _selectedLengthUnit = LengthUnit.Years;
    private IReadOnlyList<LoanScheduleRow> _schedule = [];
    private string _interestSaved = string.Empty;
    private string _periodsSaved = string.Empty;
    private decimal _paymentPerPeriod;
    private decimal _totalPaid;
    private string _balanceLeft = string.Empty;
    private decimal _totalInterestPaid;
    private decimal _totalEscrowPaid;
    private decimal _totalPrincipal;

    public decimal AssetCost
    {
        get => _assetCost;
        set => SetProperty(ref _assetCost, value);
    }

    public decimal AnnualInterestRate
    {
        get => _annualInterestRate;
        set => SetProperty(ref _annualInterestRate, value);
    }

    public decimal DownPayment
    {
        get => _downPayment;
        set => SetProperty(ref _downPayment, value);
    }

    public decimal EscrowPerPeriod
    {
        get => _escrowPerPeriod;
        set => SetProperty(ref _escrowPerPeriod, value);
    }

    public PeriodType SelectedPeriodType
    {
        get => _selectedPeriodType;
        set => SetProperty(ref _selectedPeriodType, value);
    }

    public static IEnumerable<PeriodType> PeriodTypes => Enum.GetValues(typeof(PeriodType)).Cast<PeriodType>();

    public static IEnumerable<LengthUnit> LengthUnits => [LengthUnit.Years, LengthUnit.Months];

    public LengthUnit SelectedLengthUnit
    {
        get => _selectedLengthUnit;
        set
        {
            if (SetProperty(ref _selectedLengthUnit, value))
            {
                OnPropertyChanged(nameof(IsLengthInYears));
                OnPropertyChanged(nameof(LengthLabel));
            }
        }
    }

    /// <summary>
    /// Period frequency only applies to lengths in years. Lengths in months are always monthly.
    /// </summary>
    public bool IsLengthInYears => SelectedLengthUnit == LengthUnit.Years;

    public string LengthLabel => IsLengthInYears ? "Years" : "Months";

    /// <summary>
    /// Amounts to add to the payment, by period number. Negative amounts pay less. These persist even when a period falls off the end of the schedule.
    /// </summary>
    public Dictionary<int, decimal> PaymentModifications { get; } = [];

    public IReadOnlyList<LoanScheduleRow> Schedule
    {
        get => _schedule;
        set => SetProperty(ref _schedule, value);
    }

    public decimal PaymentPerPeriod
    {
        get => _paymentPerPeriod;
        set => SetProperty(ref _paymentPerPeriod, value);
    }

    public decimal TotalPrincipal
    {
        get => _totalPrincipal;
        set => SetProperty(ref _totalPrincipal, value);
    }

    public decimal TotalInterestPaid
    {
        get => _totalInterestPaid;
        set => SetProperty(ref _totalInterestPaid, value);
    }

    public decimal TotalEscrowPaid
    {
        get => _totalEscrowPaid;
        set => SetProperty(ref _totalEscrowPaid, value);
    }

    public decimal TotalPaid
    {
        get => _totalPaid;
        set => SetProperty(ref _totalPaid, value);
    }

    /// <summary>
    /// What is still owed at the end of the loan, or empty when it is paid off.
    /// </summary>
    public string BalanceLeft
    {
        get => _balanceLeft;
        set => SetProperty(ref _balanceLeft, value);
    }

    public string InterestSaved
    {
        get => _interestSaved;
        set => SetProperty(ref _interestSaved, value);
    }

    public string PeriodsSaved
    {
        get => _periodsSaved;
        set => SetProperty(ref _periodsSaved, value);
    }

    public int Length
    {
        get => _length;
        set => SetProperty(ref _length, value);
    }
}
