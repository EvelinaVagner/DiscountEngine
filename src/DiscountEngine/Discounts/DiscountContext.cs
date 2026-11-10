using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

/// <summary>
/// Единственный изменяемый объект одного расчёта.
/// Стратегии меняют только его, движок читает итог.
/// </summary>
public sealed class DiscountContext
{
    private readonly List<AppliedDiscount> _applied = new();

    public DiscountContext(Order order)
    {
        Order = order ?? throw new ArgumentNullException(nameof(order));
        ItemsTotal = Money.Round(order.Items.Sum(i => i.Product.BasePrice * i.Quantity));
        DeliveryCost = Money.Round(order.DeliveryCost);
    }

    // Копия для «примерки» скидки без порчи реального расчёта.
    private DiscountContext(DiscountContext other)
    {
        Order = other.Order;
        ItemsTotal = other.ItemsTotal;
        DeliveryCost = other.DeliveryCost;
        AppliedPromoCode = other.AppliedPromoCode;
        _applied.AddRange(other._applied);
    }

    public Order Order { get; }

    /// <summary>Текущая сумма товаров (меняется после каждой скидки).</summary>
    public decimal ItemsTotal { get; private set; }

    /// <summary>Текущая стоимость доставки.</summary>
    public decimal DeliveryCost { get; private set; }

    /// <summary>Уже применённые скидки в порядке применения.</summary>
    public IReadOnlyList<AppliedDiscount> AppliedDiscounts => _applied;

    /// <summary>Код, который ввёл клиент.</summary>
    public string? RequestedPromoCode => Order.PromoCode;

    /// <summary>Код, который реально был применён (null, если не применялся).</summary>
    public string? AppliedPromoCode { get; private set; }

    public DiscountContext Clone() => new(this);

    public void ReduceItems(decimal amount)
    {
        if (amount <= 0) return;
        ItemsTotal = Money.Round(Math.Max(0m, ItemsTotal - amount));
    }

    public void ReduceDelivery(decimal amount)
    {
        if (amount <= 0) return;
        DeliveryCost = Money.Round(Math.Max(0m, DeliveryCost - amount));
    }

    public void Record(AppliedDiscount discount)
    {
        if (discount is null || discount.Amount <= 0) return;
        _applied.Add(discount);
    }

    public void MarkPromoApplied(string code) => AppliedPromoCode = code;
}
