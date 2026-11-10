namespace DiscountEngine.Models;

/// <summary>Товар каталога.</summary>
public sealed class Product
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal BasePrice { get; init; }
    public string Category { get; init; } = string.Empty;
}
