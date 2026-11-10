using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public enum PromoKind { Percent, Fixed }

public sealed class PromoCodeDiscount : DiscountBase
{
    private readonly PromoKind _kind;
    private readonly decimal _value;
    private readonly bool _active;
    private readonly DateTime? _validUntil;

    public PromoCodeDiscount(string name, string code, PromoKind kind, decimal value, bool active, DateTime? validUntil)
        : base(name)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Код промокода пустой", nameof(code));
        Code = code.Trim();
        _kind = kind;
        _value = value;
        _active = active;
        _validUntil = validUntil;
    }

    public string Code { get; }
    public override string? PromoCode => Code;

    // Процентный промокод живёт на процентном этапе, фиксированный — на этапе фиксированных.
    public override DiscountStage Stage =>
        _kind == PromoKind.Percent ? DiscountStage.Percent : DiscountStage.Fixed;

    public bool IsValidOn(DateTime createdAt)
    {
        if (!_active) return false;
        if (_validUntil is null) return true;
        return createdAt.Date <= _validUntil.Value.Date; // дата окончания включительна
    }

    public override AppliedDiscount? Apply(DiscountContext context)
    {
        if (!IsValidOn(context.Order.CreatedAt)) return null;
        if (context.AppliedPromoCode is not null) return null; // один раз за расчёт
        if (context.ItemsTotal <= 0) return null;

        var baseAmount = context.ItemsTotal;
        decimal amount;
        string reason;

        if (_kind == PromoKind.Percent)
        {
            amount = Math.Min(Money.Round(baseAmount * _value / 100m), baseAmount);
            reason = $"Промокод «{Code}»: скидка {_value:0.##}% от суммы {baseAmount:0.00}";
        }
        else
        {
            amount = Math.Min(Money.Round(_value), baseAmount);
            reason = $"Промокод «{Code}»: фиксированная скидка {_value:0.##}";
        }

        if (amount <= 0) return null;

        context.ReduceItems(amount);
        context.MarkPromoApplied(Code);
        return new AppliedDiscount { Name = Name, Amount = amount, Reason = reason };
    }
}
