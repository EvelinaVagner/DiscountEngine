using DiscountEngine.Models;

namespace DiscountEngine.Discounts;

public abstract class DiscountBase : IDiscount
{
    protected DiscountBase(string name) => Name = name;

    public string Name { get; }
    public abstract DiscountStage Stage { get; }
    public virtual string? PromoCode => null;
    public virtual bool CompetesWithPromo => false;
    public abstract AppliedDiscount? Apply(DiscountContext context);
}
