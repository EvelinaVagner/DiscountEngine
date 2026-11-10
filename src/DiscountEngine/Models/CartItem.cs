namespace DiscountEngine.Models;

public sealed class CartItem
{
    public Product Product { get; init; } = new();
    public int Quantity { get; init; }
}
