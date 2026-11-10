using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class FreeDeliveryDiscount : DiscountBase
{
    private readonly decimal _threshold;

    public FreeDeliveryDiscount(string name, decimal threshold) : base(name) => _threshold = threshold;

    public override DiscountStage Stage => DiscountStage.FreeDelivery;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        if (context.ItemsTotal <= _threshold) return null; // СТРОГО больше
        if (context.DeliveryCost <= 0) return null;        // уже бесплатно

        var amount = context.DeliveryCost;                 // amount = прежняя стоимость доставки
        context.ReduceDelivery(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Бесплатная доставка: сумма товаров {context.ItemsTotal:0.00} больше {_threshold:0.00}"
        };
    }
}
