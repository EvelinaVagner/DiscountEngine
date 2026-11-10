using DiscountEngine.Discounts;

namespace DiscountEngine.Configuration;

public sealed class PercentDiscountCreator : IDiscountCreator
{
    public string Type => "percent";
    public IDiscount Create(DiscountConfig config)
    {
        var value = config.Percent ?? config.Value ?? throw new ArgumentException($"Скидка «{config.Name}»: не задано value/percent");
        if (value < 0) throw new ArgumentException($"Скидка «{config.Name}»: value не может быть отрицательным");
        return new PercentDiscount(config.Name, value);
    }
}

public sealed class FixedDiscountCreator : IDiscountCreator
{
    public string Type => "fixed";
    public IDiscount Create(DiscountConfig config)
    {
        var value = config.Value ?? throw new ArgumentException($"Скидка «{config.Name}»: не задано value");
        if (value < 0) throw new ArgumentException($"Скидка «{config.Name}»: value не может быть отрицательным");
        return new FixedDiscount(config.Name, value, config.Threshold ?? 0m);
    }
}

public sealed class ThreeForTwoDiscountCreator : IDiscountCreator
{
    public string Type => "threeForTwo";
    public IDiscount Create(DiscountConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.Category)) throw new ArgumentException($"Скидка «{config.Name}»: не задана category");
        return new ThreeForTwoDiscount(config.Name, config.Category);
    }
}

public sealed class LoyaltyDiscountCreator : IDiscountCreator
{
    public string Type => "loyalty";
    public IDiscount Create(DiscountConfig config)
    {
        var percent = config.Percent ?? config.Value ?? 5m;
        var days = config.Days ?? 30;
        if (days < 0) throw new ArgumentException($"Скидка «{config.Name}»: days не может быть отрицательным");
        return new LoyaltyDiscount(config.Name, percent, days);
    }
}

public sealed class FirstOrderDiscountCreator : IDiscountCreator
{
    public string Type => "firstOrder";
    public IDiscount Create(DiscountConfig config) => new FirstOrderDiscount(config.Name, config.Percent ?? config.Value ?? 10m);
}

public sealed class FreeDeliveryDiscountCreator : IDiscountCreator
{
    public string Type => "freeDelivery";
    public IDiscount Create(DiscountConfig config)
    {
        var threshold = config.Threshold ?? throw new ArgumentException($"Скидка «{config.Name}»: не задан threshold");
        return new FreeDeliveryDiscount(config.Name, threshold);
    }
}

public sealed class PromoCodeDiscountCreator : IDiscountCreator
{
    public string Type => "promo";
    public IDiscount Create(DiscountConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.Code)) throw new ArgumentException($"Промокод «{config.Name}»: не задан code");
        if (string.IsNullOrWhiteSpace(config.Kind)) throw new ArgumentException($"Промокод «{config.Code}»: не задан kind (percent/fixed)");
        if (config.Value is null) throw new ArgumentException($"Промокод «{config.Code}»: не задан value");

        var kind = config.Kind.Trim().ToLowerInvariant() switch
        {
            "percent" => PromoKind.Percent,
            "fixed" => PromoKind.Fixed,
            _ => throw new ArgumentException($"Промокод «{config.Code}»: неизвестный kind «{config.Kind}»")
        };

        return new PromoCodeDiscount(config.Name, config.Code, kind, config.Value.Value, config.Active, config.ValidUntil);
    }
}
