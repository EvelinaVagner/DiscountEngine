namespace DiscountEngine.Models;

/// <summary>Одна реально применённая скидка для breakdown.</summary>
public sealed class AppliedDiscount
{
    public string Name { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
}
