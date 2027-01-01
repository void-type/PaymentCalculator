namespace PaymentCalculator.BlazorWasm.Shared;

/// <summary>
/// The periods a repeated modification applies to and the amount to set on each. An amount of 0 removes the modifications.
/// </summary>
public sealed record RepeatModification(IReadOnlyList<int> PeriodNumbers, decimal Amount);
