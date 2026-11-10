namespace DiscountEngine.Models;

public sealed class Customer
{
    public string Id { get; init; } = string.Empty;
    public DateTime? LastPurchaseDate { get; init; }
    public bool IsFirstOrder { get; init; }
}
