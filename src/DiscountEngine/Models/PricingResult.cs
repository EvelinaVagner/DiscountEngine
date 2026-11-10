namespace DiscountEngine.Models;

public sealed class PricingResult
{
    public decimal BaseTotal { get; init; }
    public IReadOnlyList<AppliedDiscount> AppliedDiscounts { get; init; } = Array.Empty<AppliedDiscount>();
    public decimal FinalTotal { get; init; }
}
