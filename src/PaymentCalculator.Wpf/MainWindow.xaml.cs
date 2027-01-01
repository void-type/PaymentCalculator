using PaymentCalculator.Model;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using VoidCore.Finance;
using VoidCore.Model.Events;
using VoidCore.Model.Functional;

namespace PaymentCalculator.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly EventHandlerDecorator<CalculateLoan.Request, CalculateLoan.Response> _calculateLoanHandler;

    public MainWindow()
    {
        InitializeComponent();

        SelectAllTextBoxBehavior.AddBehavior(
            AssetCostTextBox, DownPaymentTextBox, AnnualInterestRateTextBox, LengthTextBox, EscrowPerPeriodTextBox,
            RepeatAmountTextBox, RepeatFirstPeriodTextBox, RepeatLastPeriodTextBox, RepeatEveryNPeriodsTextBox);

        _calculateLoanHandler = new CalculateLoan.Handler()
            .AddRequestValidator(new CalculateLoan.RequestValidator());

        Clear();
    }

#pragma warning disable S2325 // Methods and properties that don't access instance data should be static
    private void About_MenuItem_Click(object sender, RoutedEventArgs e)
    {
        const string? version = ThisAssembly.AssemblyInformationalVersion;
        MessageBox.Show($"Version: {version}\n\nAuthor: Jeff Schreiner\n\nThis payment calculator is free to use and distribute.\n\nSee the source code at https://github.com/void-type/PaymentCalculator", "About Payment Calculator");
    }
#pragma warning restore S2325 // Methods and properties that don't access instance data should be static

    private async void CalcButton_Click(object sender, RoutedEventArgs e)
    {
        await CalcAsync();
    }

    private async void AmortizationTable_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit || e.Row.Item is not LoanScheduleRow row)
        {
            return;
        }

        // The grid pushes the edited value to the row after this event, so wait for it before reading.
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);

        AmortizationTable.CommitEdit(DataGridEditingUnit.Row, true);

        var viewModel = (LoanViewModel)DataContext;

        if (row.ModificationAmount != 0)
        {
            viewModel.PaymentModifications[row.PeriodNumber] = row.ModificationAmount;
        }
        else
        {
            viewModel.PaymentModifications.Remove(row.PeriodNumber);
        }

        await CalcAsync();
    }

    private async void ApplyRepeatButton_Click(object sender, RoutedEventArgs e)
    {
        // A box that doesn't hold a number keeps its last good value in the view model, so stop instead of applying that.
        if (Validation.GetHasError(RepeatAmountTextBox) || Validation.GetHasError(RepeatFirstPeriodTextBox)
            || Validation.GetHasError(RepeatLastPeriodTextBox) || Validation.GetHasError(RepeatEveryNPeriodsTextBox))
        {
            MessageBox.Show("Enter numbers in the highlighted repeat boxes.");
            return;
        }

        var viewModel = (LoanViewModel)DataContext;

        var result = PaymentModificationRange.GetPeriods(
            viewModel.RepeatFirstPeriod,
            viewModel.RepeatLastPeriod,
            viewModel.RepeatEveryNPeriods,
            viewModel.Schedule.Count);

        if (result.IsFailed)
        {
            ShowFailureMessages(result.Failures);
            return;
        }

        foreach (var periodNumber in result.Value)
        {
            if (viewModel.RepeatAmount == 0)
            {
                viewModel.PaymentModifications.Remove(periodNumber);
            }
            else
            {
                viewModel.PaymentModifications[periodNumber] = viewModel.RepeatAmount;
            }
        }

        await CalcAsync();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        Clear();
    }

    private static CalculateLoan.Request GetRequestFromViewModel(LoanViewModel viewModel, bool ignoreModifications = false)
    {
        return new CalculateLoan.Request
        {
            AssetCost = viewModel.AssetCost,
            DownPayment = viewModel.DownPayment,
            EscrowPerPeriod = viewModel.EscrowPerPeriod,
            LengthUnit = viewModel.SelectedLengthUnit,
            Length = viewModel.Length,
            PeriodsPerYear = (int)viewModel.SelectedPeriodType,
            AnnualInterestRate = viewModel.AnnualInterestRate / 100,
            PaymentModifications = ignoreModifications
                ? []
                : viewModel.PaymentModifications
                    .Select(m => new AmortizationPaymentModification(m.Key, m.Value))
                    .ToList()
        };
    }

    private static void ShowFailureMessages(IEnumerable<IFailure> failures)
    {
        MessageBox.Show(string.Join("\n", failures.Select(f => f.Message)));
    }

    private async Task ShowCalculationResponseAsync(CalculateLoan.Response response)
    {
        var viewModel = (LoanViewModel)DataContext;

        var interestSaved = 0m;
        var hasModifications = response.Request.PaymentModifications.Count != 0;

        // Savings only make sense once the loan is paid off. Missed payments can lower the interest paid by leaving a balance owed.
        if (hasModifications && response.BalanceLeft <= 0)
        {
            var standardResult = await _calculateLoanHandler.Handle(GetRequestFromViewModel(viewModel, ignoreModifications: true));

            if (standardResult.IsSuccess)
            {
                interestSaved = standardResult.Value.TotalInterestPaid - response.TotalInterestPaid;
            }
        }

        viewModel.TotalPrincipal = response.TotalPrincipal;
        viewModel.PaymentPerPeriod = response.PaymentPerPeriod;
        viewModel.TotalInterestPaid = response.TotalInterestPaid;
        viewModel.TotalEscrowPaid = response.TotalEscrowPaid;
        viewModel.TotalPaid = response.TotalPaid;
        viewModel.BalanceLeft = response.BalanceLeft > 0 ? $"{response.BalanceLeft:c}" : string.Empty;
        viewModel.InterestSaved = interestSaved > 0 ? $"{interestSaved:c}" : string.Empty;
        viewModel.PeriodsSaved = hasModifications && response.PeriodsAfterPayoff > 0 ? $"{response.PeriodsAfterPayoff}" : string.Empty;
        viewModel.Schedule = response.Schedule
            .Select(p => new LoanScheduleRow
            {
                PeriodNumber = p.PeriodNumber,
                InterestPayment = p.InterestPayment,
                PrincipalPayment = p.PrincipalPayment,
                InterestCapitalized = p.InterestCapitalized,
                BalanceLeft = p.BalanceLeft,
                ModificationAmount = viewModel.PaymentModifications.GetValueOrDefault(p.PeriodNumber)
            })
            .ToList();
    }

    private async Task CalcAsync()
    {
        var request = GetRequestFromViewModel((LoanViewModel)DataContext);

        // The callbacks update the view model, so they must run on the UI thread. VoidCore's Tee methods use ConfigureAwait(false),
        // which is only safe because CalculateLoan.Handler is synchronous and its task is already complete. Marshal to the Dispatcher if it becomes async.
        await _calculateLoanHandler
            .Handle(request)
            .TeeOnFailureAsync(failures => ShowFailureMessages(failures))
            .TeeOnSuccessAsync(response => ShowCalculationResponseAsync(response));
    }

    private void Clear()
    {
        DataContext = new LoanViewModel();
        AssetCostTextBox.Focus();
    }
}
