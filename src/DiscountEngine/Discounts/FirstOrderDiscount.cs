using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class FirstOrderDiscount : DiscountBase
{
    private readonly decimal _percent;

    public FirstOrderDiscount(string name, decimal percent) : base(name) => _percent = percent;

    public override DiscountStage Stage => DiscountStage.Percent;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        if (!context.Order.Customer.IsFirstOrder) return null;
        if (context.ItemsTotal <= 0) return null;

        var baseAmount = context.ItemsTotal;
        var amount = Math.Min(Money.Round(baseAmount * _percent / 100m), baseAmount);
        if (amount <= 0) return null;

        context.ReduceItems(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Первый заказ: скидка {_percent:0.##}%"
        };
    }
}
