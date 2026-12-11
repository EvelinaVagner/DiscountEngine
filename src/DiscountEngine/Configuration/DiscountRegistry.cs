using DiscountEngine.Discounts;

namespace DiscountEngine.Configuration;


public sealed class DiscountRegistry
{
    private static readonly Lazy<DiscountRegistry> LazyInstance = new(() => new DiscountRegistry());

    public static DiscountRegistry Instance => LazyInstance.Value;

    public DiscountFactory Factory { get; }

    private DiscountRegistry()
    {
        Factory = DiscountFactory.CreateDefault();
    }

    public IReadOnlyList<IDiscount> BuildFrom(IEnumerable<DiscountConfig> configs)
        => Factory.CreateAll(configs);
}
