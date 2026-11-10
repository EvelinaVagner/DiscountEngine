using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

/// <summary>Этап, на котором применяется скидка (порядок важен).</summary>
public enum DiscountStage
{
    Quantity,     // 3 по цене 2
    Percent,      // процентные (включая процентный промокод)
    Fixed,        // фиксированные (включая фиксированный промокод)
    FreeDelivery  // бесплатная доставка
}

/// <summary>
/// Единый контракт скидки. Движок знает ТОЛЬКО этот интерфейс.
/// </summary>
public interface IDiscount
{
    string Name { get; }
    DiscountStage Stage { get; }
    /// <summary>null для обычных скидок; код — для промокода.</summary>
    string? PromoCode { get; }
    /// <summary>true только для обычной процентной скидки (конфликтует с процентным промокодом).</summary>
    bool CompetesWithPromo { get; }

    /// <summary>Вернуть AppliedDiscount, если применилась; null — если нет.</summary>
    AppliedDiscount? Apply(DiscountContext context);
}
