using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public sealed class FixedDiscount : DiscountBase
{
    private readonly decimal _value;
    private readonly decimal _threshold;

    public FixedDiscount(string name, decimal value, decimal threshold) : base(name)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        if (threshold < 0) throw new ArgumentOutOfRangeException(nameof(threshold));
        _value = value;
        _threshold = threshold;
    }

    public override DiscountStage Stage => DiscountStage.Fixed;

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        if (context.ItemsTotal < _threshold) return null; // порог включителен

        var amount = Math.Min(Money.Round(_value), context.ItemsTotal);
        if (amount <= 0) return null;

        context.ReduceItems(amount);
        return new AppliedDiscount
        {
            Name = Name,
            Amount = amount,
            Reason = $"Фиксированная скидка {_value:0.##} при сумме товаров от {_threshold:0.##}"
        };
    }
}
