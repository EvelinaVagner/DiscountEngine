using DiscountEngine.Discounts;

namespace DiscountEngine.Configuration;

/// <summary>Создатель стратегии для одного значения Type.</summary>
public interface IDiscountCreator
{
    string Type { get; }
    IDiscount Create(DiscountConfig config);
}
