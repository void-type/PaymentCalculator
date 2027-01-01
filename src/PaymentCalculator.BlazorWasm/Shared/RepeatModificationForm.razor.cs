using Microsoft.AspNetCore.Components;
using PaymentCalculator.Model;
using System.ComponentModel.DataAnnotations;

namespace PaymentCalculator.BlazorWasm.Shared;

/// <summary>
/// Sets the same modification on a range of periods, such as an extra payment every month for a year.
/// </summary>
public partial class RepeatModificationForm : ComponentBase
{
    private readonly RepeatModificationViewModel _model = new();
    private IEnumerable<string> _messages = [];
    private IEnumerable<string> _fields = [];
    private int _lastNumberOfPeriods;

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The tooltip for the amount box.
    /// </summary>
    [Parameter]
    public string? AmountTitle { get; set; }

    /// <summary>
    /// The number of periods in the schedule, where a blank Last Period ends.
    /// </summary>
    [Parameter, EditorRequired]
    public int NumberOfPeriods { get; set; }

    /// <summary>
    /// The hint in the blank Last Period box, which means the last period of the schedule.
    /// </summary>
    [Parameter]
    public string LastPeriodPlaceholder { get; set; } = "End";

    [Parameter]
    public EventCallback<RepeatModification> OnApply { get; set; }

    /// <summary>
    /// A failed Apply's messages were about the old schedule, so clear them when the schedule's length changes.
    /// </summary>
    protected override void OnParametersSet()
    {
        if (NumberOfPeriods == _lastNumberOfPeriods)
        {
            return;
        }

        _lastNumberOfPeriods = NumberOfPeriods;
        _messages = [];
        _fields = [];
    }

    private async Task ApplyAsync()
    {
        var result = PeriodRange.GetPeriods(_model.FirstPeriod, _model.LastPeriod, _model.EveryNPeriods, NumberOfPeriods);

        _messages = result.Failures.Select(f => f.Message);
        _fields = result.Failures
            .Select(f => f.UiHandle)
            .Where(f => f is not null)
            .Select(f => f!);

        if (result.IsFailed)
        {
            return;
        }

        await OnApply.InvokeAsync(new RepeatModification(result.Value, _model.Amount));
    }

    private string GetInputCssForField(string fieldName)
    {
        return string.Join(" ",
            "form-control",
            (_fields.Contains(fieldName, StringComparer.Ordinal) ? "invalid" : null));
    }

    private sealed class RepeatModificationViewModel
    {
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "First Period")]
        public int FirstPeriod { get; set; } = 1;

        /// <summary>
        /// Blank for the last period.
        /// </summary>
        [Display(Name = "Last Period")]
        public int? LastPeriod { get; set; }

        [Display(Name = "Every")]
        public int EveryNPeriods { get; set; } = 1;
    }
}
