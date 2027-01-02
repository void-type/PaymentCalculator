using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PaymentCalculator.BlazorWasm.Shared;
using PaymentCalculator.Model;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using VoidCore.Finance;
using VoidCore.Model.Events;
using VoidCore.Model.Functional;

namespace PaymentCalculator.BlazorWasm.Pages;

public partial class Investment : ComponentBase
{
    private static readonly Dictionary<string, int> _contributionFrequencies = new(StringComparer.Ordinal)
    {
        ["Monthly"] = 12,
        ["Quarterly"] = 4,
        ["Yearly"] = 1
    };

    private static readonly EventHandlerDecorator<InvestmentRequest, InvestmentResponse> _calculateInvestmentHandler =
        new CalculateInvestment.Handler()
            .AddRequestValidator(new CalculateInvestment.RequestValidator());

    private EditContext? _editContext;
    private InvestmentInputViewModel _inputModel = new();
    private InvestmentOutputViewModel _outputModel = new();
    private IEnumerable<string> _validationMessages = [];
    private IEnumerable<string> _validationFields = [];
    private bool _hasUnreadableInput;

    protected override void OnInitialized()
    {
        Clear();
    }

    private async Task CalcAsync()
    {
        ShowFailureMessages([]);

        // A box that holds something other than a number keeps its last good value in the model, so don't show results for numbers the user can't see.
        if (_editContext?.GetValidationMessages().Any() == true)
        {
            _outputModel = new InvestmentOutputViewModel();
            return;
        }

        var requestResult = CalculateInvestment.CreateRequest(
            _inputModel.InitialInvestment,
            _inputModel.PeriodicContribution,
            _inputModel.AnnualReturnRate / 100,
            _inputModel.LengthUnit,
            _inputModel.Length,
            _inputModel.PeriodsPerYear,
            _inputModel.ContributionModifications.Select(m => new InvestmentContributionModification(m.Key, m.Value)));

        if (requestResult.IsFailed)
        {
            ShowFailureMessages(requestResult.Failures);
            return;
        }

        await _calculateInvestmentHandler
            .Handle(requestResult.Value)
            .TeeOnFailureAsync(failures => ShowFailureMessages(failures))
            .TeeOnSuccessAsync(async response => await ShowOutput(response));
    }

    private async Task ShowOutput(InvestmentResponse response)
    {
        _outputModel = new InvestmentOutputViewModel
        {
            FinalValue = $"{response.FinalValue:c}",
            TotalContributions = $"{response.TotalContributions:c}",
            TotalInterestEarned = $"{response.TotalInterestEarned:c}",
            Schedule = response.Schedule
                .Select(p => new InvestmentOutputPeriodViewModel(
                    p.PeriodNumber,
                    p.PeriodNumber.ToString(CultureInfo.CurrentCulture),
                    $"{p.Contribution:c}",
                    $"{p.InterestEarned:c}",
                    $"{p.PeriodEndBalance:c}"))
                .ToList()
        };

        await Task.CompletedTask;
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
        _inputModel = new InvestmentInputViewModel
        {
            Length = 30,
            LengthUnit = LengthUnit.Years
        };
        _outputModel = new InvestmentOutputViewModel();
        _validationMessages = [];
        _validationFields = [];

        if (_editContext is not null)
        {
            _editContext.OnValidationStateChanged -= HandleValidationStateChanged;
        }

        _hasUnreadableInput = false;
        _editContext = new EditContext(_inputModel);
        _editContext.OnValidationStateChanged += HandleValidationStateChanged;
    }

    /// <summary>
    /// Recalculates once every box holds a number again. Typing back the value a box had before it was cleared doesn't change the model,
    /// so the field's own recalculation doesn't run.
    /// </summary>
    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs e)
    {
        var hasUnreadableInput = _editContext?.GetValidationMessages().Any() == true;
        var becameReadable = _hasUnreadableInput && !hasUnreadableInput;
        _hasUnreadableInput = hasUnreadableInput;

        if (!becameReadable)
        {
            return;
        }

        _ = InvokeAsync(async () =>
        {
            await CalcAsync();
            StateHasChanged();
        });
    }

    private string GetContributionChangeInputValue(int periodNumber)
    {
        return NumberInput.Format(_inputModel.ContributionModifications.GetValueOrDefault(periodNumber));
    }

    /// <summary>
    /// A cleared box removes the change.
    /// </summary>
    private async Task SetContributionChangeFromInputAsync(int periodNumber, string? inputValue)
    {
        SetContributionChange(periodNumber, NumberInput.ParseOrZero(inputValue));

        await CalcAsync();
    }

    /// <summary>
    /// Sets the contribution change for every period in the repeat range, then recalculates. An amount of 0 removes them.
    /// </summary>
    private async Task ApplyRepeatAsync(RepeatModification repeat)
    {
        foreach (var periodNumber in repeat.PeriodNumbers)
        {
            SetContributionChange(periodNumber, repeat.Amount);
        }

        await CalcAsync();
    }

    private void SetContributionChange(int periodNumber, decimal amount)
    {
        if (amount == 0)
        {
            _inputModel.ContributionModifications.Remove(periodNumber);
            return;
        }

        _inputModel.ContributionModifications[periodNumber] = amount;
    }

    private string GetInputCssForField(string fieldName, string baseCssClass = "form-control")
    {
        return string.Join(" ",
            baseCssClass,
            (_validationFields.Contains(fieldName, StringComparer.Ordinal) ? "invalid" : null));
    }

    private sealed class InvestmentInputViewModel
    {
        [Display(Name = "Initial Investment")]
        public decimal InitialInvestment { get; set; }

        [Display(Name = "Periodic Contribution")]
        public decimal PeriodicContribution { get; set; }

        [Display(Name = "Annual Return Rate")]
        public decimal AnnualReturnRate { get; set; }

        [Display(Name = "Length Unit")]
        public LengthUnit LengthUnit { get; set; } = LengthUnit.Years;

        [Display(Name = "Length")]
        public int Length { get; set; } = 30;

        [Display(Name = "Contribution Frequency")]
        public int PeriodsPerYear { get; set; } = 12;

        /// <summary>
        /// Amounts to add to the contribution, by period number. A contribution below zero is a withdrawal.
        /// </summary>
        [Display(Name = "Contribution Changes")]
        public Dictionary<int, decimal> ContributionModifications { get; set; } = [];
    }

    private sealed class InvestmentOutputViewModel
    {
        public string FinalValue { get; set; } = string.Empty;
        public string TotalContributions { get; set; } = string.Empty;
        public string TotalInterestEarned { get; set; } = string.Empty;
        public List<InvestmentOutputPeriodViewModel> Schedule { get; set; } = [];
    }

    private sealed class InvestmentOutputPeriodViewModel(int number, string periodNumber, string contribution, string interestEarned, string periodEndBalance)
    {
        public int Number { get; } = number;
        public string PeriodNumber { get; } = periodNumber;
        public string Contribution { get; } = contribution;
        public string InterestEarned { get; } = interestEarned;
        public string PeriodEndBalance { get; } = periodEndBalance;
    }
}
