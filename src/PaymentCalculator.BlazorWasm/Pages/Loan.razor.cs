using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using PaymentCalculator.Model;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VoidCore.Finance;
using VoidCore.Model.Events;
using VoidCore.Model.Functional;

namespace PaymentCalculator.BlazorWasm.Pages;

public partial class Loan : ComponentBase
{
    private static readonly Dictionary<string, int> _periodFrequencies = new(StringComparer.Ordinal)
    {
        ["Monthly"] = 12,
        ["Quarterly"] = 4,
        ["Yearly"] = 1
    };

    private static readonly EventHandlerDecorator<CalculateLoan.Request, CalculateLoan.Response> _calculateLoanHandler =
        new CalculateLoan.Handler()
            .AddRequestValidator(new CalculateLoan.RequestValidator());

    private EditContext? _editContext;
    private AmortizationInputViewModel _inputModel = new();
    private AmortizationOutputViewModel _outputModel = new();
    private IEnumerable<string> _validationMessages = [];
    private IEnumerable<string> _validationFields = [];
    private RepeatModificationViewModel _repeatModel = new();
    private IEnumerable<string> _repeatMessages = [];
    private IEnumerable<string> _repeatFields = [];

    protected override void OnInitialized()
    {
        _editContext = new EditContext(_inputModel);
        Clear();
    }

    private async Task CalcAsync()
    {
        ShowFailureMessages([]);

        var request = ConvertToRequest(_inputModel);

        await _calculateLoanHandler
            .Handle(request)
            .TeeOnFailureAsync(failures => ShowFailureMessages(failures))
            .TeeOnSuccessAsync(async response => await ShowOutput(response));
    }

    private static CalculateLoan.Request ConvertToRequest(AmortizationInputViewModel inputModel, bool ignoreModifications = false)
    {
        var modifications = inputModel.PaymentModifications
            .Select(m => new AmortizationPaymentModification(m.Key, m.Value))
            .ToList();

        return new CalculateLoan.Request
        {
            AssetCost = inputModel.AssetCost,
            DownPayment = inputModel.DownPayment,
            EscrowPerPeriod = inputModel.EscrowPerPeriod,
            LengthUnit = inputModel.LengthUnit,
            Length = inputModel.Length,
            PeriodsPerYear = inputModel.PeriodsPerYear,
            AnnualInterestRate = inputModel.AnnualInterestRate / 100,
            PaymentModifications = ignoreModifications ? [] : modifications
        };
    }

    private async Task ShowOutput(CalculateLoan.Response response)
    {
        var interestSaved = 0m;

        // Savings only make sense once the loan is paid off. Missed payments can lower the interest paid by leaving a balance owed.
        if (response.Request.PaymentModifications.Count != 0 && response.BalanceLeft <= 0)
        {
            var request = response.Request with
            {
                PaymentModifications = []
            };

            var standardResponseResult = await _calculateLoanHandler.Handle(request);

            if (standardResponseResult.IsSuccess)
            {
                var standardResponse = standardResponseResult.Value;
                interestSaved = standardResponse.TotalInterestPaid - response.TotalInterestPaid;
            }
        }

        _outputModel = new AmortizationOutputViewModel
        {
            TotalPrincipal = $"{response.TotalPrincipal:c}",
            PaymentPerPeriod = $"{response.PaymentPerPeriod:c}",
            TotalInterestPaid = $"{response.TotalInterestPaid:c}",
            TotalEscrowPaid = $"{response.TotalEscrowPaid:c}",
            TotalPaid = $"{response.TotalPaid:c}",
            BalanceLeft = response.BalanceLeft > 0 ? $"{response.BalanceLeft:c}" : string.Empty,
            InterestSaved = interestSaved > 0 ? $"{interestSaved:c}" : string.Empty,
            PeriodsSaved = response.Request.PaymentModifications.Count != 0 && response.PeriodsAfterPayoff > 0 ? $"{response.PeriodsAfterPayoff}" : string.Empty,
            Schedule = response.Schedule
                .Select(p => new AmortizationOutputPeriodViewModel(
                    p.PeriodNumber,
                    p.InterestPayment,
                    p.PrincipalPayment,
                    p.InterestCapitalized,
                    p.BalanceLeft))
                .ToList()
        };
    }

    private void ShowFailureMessages(IEnumerable<IFailure> failures)
    {
        _validationMessages = failures.Select(f => f.Message);
        _validationFields = failures
            .Select(f => f.UiHandle)
            .Where(f => f is not null)
            .Select(f => f!);
    }

    private void Clear()
    {
        _inputModel = new AmortizationInputViewModel();
        _outputModel = new AmortizationOutputViewModel();
        _validationMessages = [];
        _validationFields = [];
        _repeatModel = new RepeatModificationViewModel();
        _repeatMessages = [];
        _repeatFields = [];

        _editContext = new EditContext(_inputModel);
    }

    private async Task HandleKeyPressAsync(KeyboardEventArgs eventArgs)
    {
        if (eventArgs.Key == "enter")
        {
            await CalcAsync();
        }
    }

    /// <summary>
    /// Number inputs always use invariant text (a period for the decimal point), whatever the browser's language.
    /// </summary>
    private string GetModificationInputValue(string periodNumberStr)
    {
        return GetModificationForPeriod(periodNumberStr).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Number inputs send invariant text, or an empty string when the box is cleared or holds something that isn't a number. Empty removes the modification.
    /// </summary>
    private async Task SetModificationFromInputAsync(string periodNumberStr, string? inputValue)
    {
        var amount = decimal.TryParse(inputValue, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;

        await SetModificationForPeriod(periodNumberStr, amount);
    }

    private decimal GetModificationForPeriod(string periodNumberStr)
    {
        if (int.TryParse(periodNumberStr, NumberStyles.Integer, CultureInfo.CurrentCulture, out var periodNumber))
        {
            return _inputModel.PaymentModifications.GetValueOrDefault(periodNumber);
        }
        return 0m;
    }

    private async Task SetModificationForPeriod(string periodNumberStr, decimal amount)
    {
        if (_outputModel.Schedule.Count == 0)
        {
            return;
        }

        if (int.TryParse(periodNumberStr, NumberStyles.Integer, CultureInfo.CurrentCulture, out var periodNumber))
        {
            SetModification(periodNumber, amount);
        }

        await CalcAsync();
    }

    /// <summary>
    /// Sets the modification for every period in the repeat range, then recalculates. An amount of 0 removes them.
    /// </summary>
    private async Task ApplyRepeatAsync()
    {
        var result = PaymentModificationRange.GetPeriods(
            _repeatModel.FirstPeriod,
            _repeatModel.LastPeriod,
            _repeatModel.EveryNPeriods,
            _outputModel.Schedule.Count);

        _repeatMessages = result.Failures.Select(f => f.Message);
        _repeatFields = result.Failures
            .Select(f => f.UiHandle)
            .Where(f => f is not null)
            .Select(f => f!);

        if (result.IsFailed)
        {
            return;
        }

        foreach (var periodNumber in result.Value)
        {
            SetModification(periodNumber, _repeatModel.Amount);
        }

        await CalcAsync();
    }

    private void SetModification(int periodNumber, decimal amount)
    {
        if (amount == 0)
        {
            _inputModel.PaymentModifications.Remove(periodNumber);
            return;
        }

        _inputModel.PaymentModifications[periodNumber] = amount;
    }

    private string GetRepeatInputCssForField(string fieldName)
    {
        return string.Join(" ",
            "form-control",
            (_repeatFields.Contains(fieldName, StringComparer.Ordinal) ? "invalid" : null));
    }

    private string GetInputCssForField(string fieldName)
    {
        return string.Join(" ",
            "form-control",
            (_validationFields.Contains(fieldName, StringComparer.Ordinal) ? "invalid" : null));
    }

    private sealed class AmortizationInputViewModel
    {
        [Display(Name = "Asset Cost")]
        public decimal AssetCost { get; set; }

        [Display(Name = "Down Payment")]
        public decimal DownPayment { get; set; }

        [Display(Name = "Escrow per Period")]
        public decimal EscrowPerPeriod { get; set; }

        [Display(Name = "Length Unit")]
        public LengthUnit LengthUnit { get; set; } = LengthUnit.Years;

        [Display(Name = "Length")]
        public int Length { get; set; } = 30;

        [Display(Name = "Periods per Year")]
        public int PeriodsPerYear { get; set; } = 12;

        [Display(Name = "Interest Rate (APR %)")]
        public decimal AnnualInterestRate { get; set; }

        /// <summary>
        /// Amounts to add to the payment, by period number. Negative amounts pay less.
        /// </summary>
        [Display(Name = "Payment Modifications")]
        public Dictionary<int, decimal> PaymentModifications { get; set; } = [];
    }

    private sealed class RepeatModificationViewModel
    {
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "First Period")]
        public int FirstPeriod { get; set; } = 1;

        /// <summary>
        /// Blank for the end of the loan.
        /// </summary>
        [Display(Name = "Last Period")]
        public int? LastPeriod { get; set; }

        [Display(Name = "Every")]
        public int EveryNPeriods { get; set; } = 1;
    }

    private sealed class AmortizationOutputViewModel
    {
        public string TotalPrincipal { get; set; } = string.Empty;
        public string PaymentPerPeriod { get; set; } = string.Empty;
        public string TotalInterestPaid { get; set; } = string.Empty;
        public string TotalEscrowPaid { get; set; } = string.Empty;
        public string TotalPaid { get; set; } = string.Empty;
        public string BalanceLeft { get; set; } = string.Empty;
        public string InterestSaved { get; set; } = string.Empty;
        public string PeriodsSaved { get; set; } = string.Empty;
        public List<AmortizationOutputPeriodViewModel> Schedule { get; set; } = [];
    }

    private sealed class AmortizationOutputPeriodViewModel(int periodNumber, decimal interestPayment, decimal principalPayment, decimal interestCapitalized, decimal balanceLeft)
    {
        public string PeriodNumber { get; } = periodNumber.ToString(CultureInfo.CurrentCulture);
        public string InterestPayment { get; } = $"{interestPayment:c}";
        public string PrincipalPayment { get; } = $"{principalPayment:c}";
        public string InterestCapitalized { get; } = $"{interestCapitalized:c}";
        public string BalanceLeft { get; } = $"{balanceLeft:c}";
    }
}
