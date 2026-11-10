using DiscountEngine.Discounts;

namespace DiscountEngine.Configuration;

/// <summary>
/// Фабрика: превращает DiscountConfig в объект IDiscount.
/// Единственное место, где вообще упоминается type.
/// </summary>
public sealed class DiscountFactory
{
    private readonly Dictionary<string, IDiscountCreator> _creators = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IDiscountCreator creator)
    {
        if (creator is null) throw new ArgumentNullException(nameof(creator));
        _creators[creator.Type] = creator;
    }

    public IDiscount Create(DiscountConfig config)
    {
        if (config is null) throw new ArgumentNullException(nameof(config));
        if (string.IsNullOrWhiteSpace(config.Type)) throw new ArgumentException("В конфигурации не указан type");
        if (!_creators.TryGetValue(config.Type.Trim(), out var creator))
            throw new InvalidOperationException($"Неизвестный тип скидки: «{config.Type}»");
        return creator.Create(config);
    }

    public IReadOnlyList<IDiscount> CreateAll(IEnumerable<DiscountConfig> configs)
        => configs.Select(Create).ToList();

    /// <summary>Фабрика со всеми стандартными типами скидок.</summary>
    public static DiscountFactory CreateDefault()
    {
        var factory = new DiscountFactory();
        factory.Register(new ThreeForTwoDiscountCreator());
        factory.Register(new PercentDiscountCreator());
        factory.Register(new FixedDiscountCreator());
        factory.Register(new LoyaltyDiscountCreator());
        factory.Register(new FirstOrderDiscountCreator());
        factory.Register(new FreeDeliveryDiscountCreator());
        factory.Register(new PromoCodeDiscountCreator());
        return factory;
    }
}
