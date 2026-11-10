using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class PercentDiscount : DiscountBase
{
    private readonly decimal _percent;

    public PercentDiscount(string name, decimal percent) : base(name)
    {
        if (percent < 0) throw new ArgumentOutOfRangeException(nameof(percent));
        _percent = percent;
    }

    public override DiscountStage Stage => DiscountStage.Percent;

    // Именно эта скидка конкурирует с процентным промокодом.
    public override bool CompetesWithPromo => true;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        var baseAmount = context.ItemsTotal;
        if (baseAmount <= 0) return null;

        var amount = Math.Min(Money.Round(baseAmount * _percent / 100m), baseAmount);
        if (amount <= 0) return null;

        context.ReduceItems(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Скидка {_percent:0.##}% от суммы товаров {baseAmount:0.00}"
        };
    }
}
