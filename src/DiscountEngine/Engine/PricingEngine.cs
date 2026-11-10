using DiscountEngine.Discounts;
using DiscountEngine.Models;

namespace DiscountEngine.Engine;

/// <summary>
/// Оркестратор расчёта. Работает ТОЛЬКО с IDiscount — никаких проверок конкретных классов.
/// </summary>
public sealed class PricingEngine
{
    private readonly IReadOnlyList<IDiscount> _strategies;

    public PricingEngine(IEnumerable<IDiscount> strategies)
        => _strategies = strategies?.ToList() ?? throw new ArgumentNullException(nameof(strategies));

    public PricingResult Calculate(Order order)
    {
        Validate(order);
        var context = new DiscountContext(order);

        // Этап 1: 3 по цене 2
        foreach (var s in _strategies.Where(s => s.Stage == DiscountStage.Quantity))
            TryApply(s, context);

        // Этап 2: процентные (внутри — сравнение с промокодом)
        ApplyPercentStage(context);

        // Этап 3: фиксированные (включая фиксированный промокод)
        foreach (var s in _strategies.Where(s => s.Stage == DiscountStage.Fixed))
            TryApply(s, context);

        // Этап 4: бесплатная доставка
        foreach (var s in _strategies.Where(s => s.Stage == DiscountStage.FreeDelivery))
            TryApply(s, context);

        var baseTotal = Money.Round(order.Items.Sum(i => i.Product.BasePrice * i.Quantity) + order.DeliveryCost);

        return new PricingResult
        {
            BaseTotal = baseTotal,
            AppliedDiscounts = context.AppliedDiscounts.ToList(),
            FinalTotal = Money.Round(context.ItemsTotal + context.DeliveryCost)
        };
    }

    private void ApplyPercentStage(DiscountContext context)
    {
        var order = context.Order;

        // Процентный промокод, подходящий под введённый код.
        var promo = _strategies.FirstOrDefault(s =>
            s.Stage == DiscountStage.Percent &&
            s.PromoCode is not null &&
            string.Equals(s.PromoCode, order.PromoCode?.Trim(), StringComparison.OrdinalIgnoreCase));

        // Обычные процентные скидки — они конкурируют с промокодом.
        var competing = _strategies
            .Where(s => s.Stage == DiscountStage.Percent && s.CompetesWithPromo)
            .ToList();

        // Лояльность / первый заказ — комбинируются с победителем, идут после него.
        var combinable = _strategies
            .Where(s => s.Stage == DiscountStage.Percent && !s.CompetesWithPromo && s.PromoCode is null)
            .ToList();

        if (promo is not null && competing.Count > 0)
        {
            var promoBenefit = Simulate(promo, context);
            var competingBenefit = SimulateGroup(competing, context);

            if (promoBenefit > 0 && promoBenefit >= competingBenefit)
                TryApply(promo, context);        // при равенстве выигрывает промокод
            else
                foreach (var s in competing) TryApply(s, context);
        }
        else
        {
            foreach (var s in competing) TryApply(s, context);
            if (promo is not null) TryApply(promo, context);
        }

        foreach (var s in combinable) TryApply(s, context);
    }

    // «Примерка» на копии контекста — реальные суммы не трогаем.
    private static decimal Simulate(IDiscount strategy, DiscountContext context)
    {
        var clone = context.Clone();
        return strategy.Apply(clone)?.Amount ?? 0m;
    }

    private static decimal SimulateGroup(IEnumerable<IDiscount> strategies, DiscountContext context)
    {
        var clone = context.Clone();
        decimal sum = 0;
        foreach (var s in strategies) sum += s.Apply(clone)?.Amount ?? 0m;
        return sum;
    }

    private static void TryApply(IDiscount strategy, DiscountContext context)
    {
        // Промокод применяем только если код совпал с кодом заказа.
        if (strategy.PromoCode is not null &&
            !string.Equals(strategy.PromoCode, context.Order.PromoCode?.Trim(), StringComparison.OrdinalIgnoreCase))
            return;

        var applied = strategy.Apply(context);
        if (applied is { Amount: > 0 })
            context.Record(applied);
    }

    private static void Validate(Order order)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));
        if (order.Customer is null) throw new ArgumentException("customer обязателен");
        if (order.DeliveryCost < 0) throw new ArgumentException("deliveryCost не может быть отрицательным");

        foreach (var item in order.Items)
        {
            if (item is null) throw new ArgumentException("Позиция заказа не может быть null");
            if (item.Product is null) throw new ArgumentException("product обязателен");
            if (item.Quantity <= 0) throw new ArgumentException("quantity должен быть больше 0");
            if (item.Product.BasePrice < 0) throw new ArgumentException("basePrice не может быть отрицательным");
        }
    }
}
