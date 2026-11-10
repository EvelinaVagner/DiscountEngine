using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class LoyaltyDiscount : DiscountBase
{
    private readonly decimal _percent;
    private readonly int _days;

    public LoyaltyDiscount(string name, decimal percent, int days) : base(name)
    {
        if (percent < 0) throw new ArgumentOutOfRangeException(nameof(percent));
        if (days < 0) throw new ArgumentOutOfRangeException(nameof(days));
        _percent = percent;
        _days = days;
    }

    public override DiscountStage Stage => DiscountStage.Percent;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        var last = context.Order.Customer.LastPurchaseDate;
        if (last is null) return null;

        var created = context.Order.CreatedAt.Date;
        var lastDate = last.Value.Date;

        if (lastDate > created) return null; // будущая дата — некорректна

        var days = (created - lastDate).Days;
        if (days > _days) return null;       // ровно 30 подходит

        if (context.ItemsTotal <= 0) return null;

        var baseAmount = context.ItemsTotal;
        var amount = Math.Min(Money.Round(baseAmount * _percent / 100m), baseAmount);
        if (amount <= 0) return null;

        context.ReduceItems(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Последняя покупка была {days} дн. назад (допустимо ≤ {_days})"
        };
    }
}
