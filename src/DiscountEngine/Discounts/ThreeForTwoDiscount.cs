using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class ThreeForTwoDiscount : DiscountBase
{
    private readonly string _category;

    public ThreeForTwoDiscount(string name, string category) : base(name)
    {
        if (string.IsNullOrWhiteSpace(category)) throw new ArgumentException("Категория обязательна", nameof(category));
        _category = category;
    }

    public override DiscountStage Stage => DiscountStage.Quantity;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        // Собираем цены всех единиц нужной категории
        var prices = new List<decimal>();
        foreach (var item in context.Order.Items)
        {
            if (!string.Equals(item.Product.Category, _category, StringComparison.Ordinal)) continue;
            for (var i = 0; i < item.Quantity; i++) prices.Add(item.Product.BasePrice);
        }

        // Бесплатных = floor(количество / 3). Это k самых дешёвых единиц.
        var freeCount = prices.Count / 3;
        if (freeCount == 0) return null;

        prices.Sort();
        var amount = Money.Round(prices.Take(freeCount).Sum());
        amount = Math.Min(amount, context.ItemsTotal);
        if (amount <= 0) return null;

        context.ReduceItems(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Категория «{_category}»: {prices.Count} ед., {freeCount} бесплатно"
        };
    }
}
