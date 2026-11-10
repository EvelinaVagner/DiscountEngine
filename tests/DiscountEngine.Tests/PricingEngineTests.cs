using DiscountEngine.Configuration;
using DiscountEngine.Discounts;
using DiscountEngine.Engine;
using DiscountEngine.Models;
using Xunit;

namespace DiscountEngine.Tests;

public class PricingEngineTests
{
    // ---------------- helpers ----------------

    private static Product P(string name, decimal price, string category = "Разное")
        => new() { Id = name, Name = name, BasePrice = price, Category = category };

    private static CartItem Item(Product p, int qty) => new() { Product = p, Quantity = qty };

    private static Order OrderOf(
        IEnumerable<CartItem> items,
        string? promo = null,
        decimal delivery = 0m,
        Customer? customer = null,
        DateTime? createdAt = null)
        => new()
        {
            Id = "ORD-1",
            Customer = customer ?? new Customer { Id = "C-1" },
            Items = items.ToList(),
            PromoCode = promo,
            DeliveryCost = delivery,
            CreatedAt = createdAt ?? new DateTime(2024, 10, 1)
        };

    private static PricingEngine EngineFrom(params DiscountConfig[] configs)
        => new(DiscountRegistry.Instance.BuildFrom(configs));

    private static DiscountConfig ThreeForTwo(string category, string name = "3 по цене 2")
        => new() { Type = "threeForTwo", Name = name, Category = category };

    private static DiscountConfig Percent(decimal value, string name = "Процент")
        => new() { Type = "percent", Name = name, Value = value };

    private static DiscountConfig Fixed(decimal value, decimal threshold, string name = "Фикс")
        => new() { Type = "fixed", Name = name, Value = value, Threshold = threshold };

    private static DiscountConfig Promo(string code, string kind, decimal value,
        string? name = null, DateTime? validUntil = null, bool active = true)
        => new() { Type = "promo", Name = name ?? $"Промокод {code}", Code = code, Kind = kind, Value = value, ValidUntil = validUntil, Active = active };

    private static DiscountConfig Loyalty(decimal percent = 5m, int days = 30, string name = "Лояльность")
        => new() { Type = "loyalty", Name = name, Percent = percent, Days = days };

    private static DiscountConfig FreeDelivery(decimal threshold, string name = "Бесплатная доставка")
        => new() { Type = "freeDelivery", Name = name, Threshold = threshold };

    // ---------------- 3 по цене 2 ----------------

    [Fact]
    public void ThreeForTwo_TakesCheapestUnits()
    {
        var engine = EngineFrom(ThreeForTwo("Книги"));
        var order = OrderOf(new[] { Item(P("A", 100m, "Книги"), 2), Item(P("B", 300m, "Книги"), 1) });
        var result = engine.Calculate(order);

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal(100m, d.Amount);
        Assert.Equal(400m, result.FinalTotal);
    }

    [Fact]
    public void ThreeForTwo_NotApplied_WhenLessThanThreeUnits()
    {
        var engine = EngineFrom(ThreeForTwo("Книги"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("A", 100m, "Книги"), 2) }));

        Assert.Empty(result.AppliedDiscounts);
        Assert.Equal(200m, result.FinalTotal);
    }

    [Fact]
    public void ThreeForTwo_SixUnits_TwoFree()
    {
        var engine = EngineFrom(ThreeForTwo("Книги"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("A", 100m, "Книги"), 6) }));

        Assert.Equal(200m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(400m, result.FinalTotal);
    }

    [Fact]
    public void ThreeForTwo_ThenPercent_AppliesToRemainder()
    {
        var engine = EngineFrom(ThreeForTwo("Книги"), Percent(10m, "10%"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("A", 100m, "Книги"), 3) }));

        Assert.Collection(result.AppliedDiscounts,
            d => { Assert.Equal("3 по цене 2", d.Name); Assert.Equal(100m, d.Amount); },
            d => { Assert.Equal("10%", d.Name); Assert.Equal(20m, d.Amount); });
        Assert.Equal(180m, result.FinalTotal);
    }

    // ---------------- процент / фикс ----------------

    [Fact]
    public void Percent_NotApplied_OnEmptyCart()
    {
        var engine = EngineFrom(Percent(10m));
        var result = engine.Calculate(OrderOf(Array.Empty<CartItem>()));

        Assert.Empty(result.AppliedDiscounts);
        Assert.Equal(0m, result.FinalTotal);
    }

    [Fact]
    public void Fixed_AtThreshold_Applies()
    {
        var engine = EngineFrom(Fixed(500m, 3000m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 3000m), 1) }));

        Assert.Equal(500m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(2500m, result.FinalTotal);
    }

    [Fact]
    public void Fixed_BelowThreshold_DoesNotApply()
    {
        var engine = EngineFrom(Fixed(500m, 3000m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 2999.99m), 1) }));

        Assert.Empty(result.AppliedDiscounts);
        Assert.Equal(2999.99m, result.FinalTotal);
    }

    [Fact]
    public void Fixed_DoesNotPushTotalBelowZero()
    {
        var engine = EngineFrom(Fixed(500m, 0m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 100m), 1) }));

        Assert.Equal(100m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(0m, result.FinalTotal);
    }

    // ---------------- доставка ----------------

    [Fact]
    public void FreeDelivery_StrictlyGreater_Applies()
    {
        var engine = EngineFrom(FreeDelivery(1000m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000.01m), 1) }, delivery: 300m));

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal(300m, d.Amount);
        Assert.Equal(1000.01m, result.FinalTotal);
    }

    [Fact]
    public void FreeDelivery_Equal_DoesNotApply()
    {
        var engine = EngineFrom(FreeDelivery(1000m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, delivery: 300m));

        Assert.Empty(result.AppliedDiscounts);
        Assert.Equal(1300m, result.FinalTotal);
    }

    // ---------------- лояльность ----------------

    [Fact]
    public void Loyalty_Exactly30Days_Applies()
    {
        var engine = EngineFrom(Loyalty(5m, 30));
        var customer = new Customer { Id = "C", LastPurchaseDate = new DateTime(2024, 9, 1) };
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, customer: customer, createdAt: new DateTime(2024, 10, 1)));

        Assert.Equal(50m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(950m, result.FinalTotal);
    }

    [Fact]
    public void Loyalty_31Days_DoesNotApply()
    {
        var engine = EngineFrom(Loyalty(5m, 30));
        var customer = new Customer { Id = "C", LastPurchaseDate = new DateTime(2024, 8, 31) };
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, customer: customer, createdAt: new DateTime(2024, 10, 1)));

        Assert.Empty(result.AppliedDiscounts);
    }

    [Fact]
    public void Loyalty_FutureDate_DoesNotApply()
    {
        var engine = EngineFrom(Loyalty());
        var customer = new Customer { Id = "C", LastPurchaseDate = new DateTime(2024, 10, 2) };
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, customer: customer, createdAt: new DateTime(2024, 10, 1)));

        Assert.Empty(result.AppliedDiscounts);
    }

    [Fact]
    public void Loyalty_NoLastPurchase_DoesNotApply()
    {
        var engine = EngineFrom(Loyalty());
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }));

        Assert.Empty(result.AppliedDiscounts);
    }

    // ---------------- первый заказ ----------------

    [Fact]
    public void FirstOrder_Applies()
    {
        var engine = EngineFrom(new DiscountConfig { Type = "firstOrder", Name = "Первый заказ", Percent = 10m });
        var customer = new Customer { Id = "C", IsFirstOrder = true };
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, customer: customer));

        Assert.Equal(100m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(900m, result.FinalTotal);
    }

    // ---------------- промокоды ----------------

    [Fact]
    public void Promo_ValidOnEndDate_Applies()
    {
        var engine = EngineFrom(Promo("SALE", "percent", 10m, validUntil: new DateTime(2024, 10, 1)));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "SALE", createdAt: new DateTime(2024, 10, 1)));

        Assert.Equal(100m, Assert.Single(result.AppliedDiscounts).Amount);
    }

    [Fact]
    public void Promo_Expired_DoesNotApply_AndPercentFallsBack()
    {
        var engine = EngineFrom(
            Percent(10m, "Осень"),
            Promo("OLD", "percent", 50m, validUntil: new DateTime(2024, 9, 30)));

        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "OLD", createdAt: new DateTime(2024, 10, 1)));

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal("Осень", d.Name);
        Assert.Equal(100m, d.Amount);
    }

    [Fact]
    public void Promo_UnknownCode_DoesNotApply()
    {
        var engine = EngineFrom(Promo("SALE", "percent", 10m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "NOPE"));

        Assert.Empty(result.AppliedDiscounts);
    }

    [Fact]
    public void Promo_Inactive_DoesNotApply()
    {
        var engine = EngineFrom(Promo("SALE", "percent", 10m, active: false));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "SALE"));

        Assert.Empty(result.AppliedDiscounts);
    }

    [Fact]
    public void Promo_BeatsPercent_WhenMoreProfitable()
    {
        var engine = EngineFrom(Percent(10m, "Осень"), Promo("SALE", "percent", 15m, name: "Промо 15"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "SALE"));

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal("Промо 15", d.Name);
        Assert.Equal(150m, d.Amount);
        Assert.Equal(850m, result.FinalTotal);
    }

    [Fact]
    public void Percent_BeatsPromo_WhenMoreProfitable()
    {
        var engine = EngineFrom(Percent(20m, "Осень"), Promo("SALE", "percent", 15m, name: "Промо 15"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "SALE"));

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal("Осень", d.Name);
        Assert.Equal(200m, d.Amount);
    }

    [Fact]
    public void Tie_PromoWins()
    {
        var engine = EngineFrom(Percent(10m, "Осень"), Promo("SALE", "percent", 10m, name: "Промо 10"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 1000m), 1) }, promo: "SALE"));

        var d = Assert.Single(result.AppliedDiscounts);
        Assert.Equal("Промо 10", d.Name);
    }

    [Fact]
    public void FixedPromo_AppliesInFixedStage()
    {
        var engine = EngineFrom(Percent(10m, "Осень"), Promo("SAVE500", "fixed", 500m, name: "Промо 500"));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 2000m), 1) }, promo: "SAVE500"));

        Assert.Collection(result.AppliedDiscounts,
            d => { Assert.Equal("Осень", d.Name); Assert.Equal(200m, d.Amount); },
            d => { Assert.Equal("Промо 500", d.Name); Assert.Equal(500m, d.Amount); });
        Assert.Equal(1300m, result.FinalTotal);
    }

    // ---------------- округление ----------------

    [Fact]
    public void Rounding_HalfToEven_Down()
    {
        var engine = EngineFrom(Percent(10m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 2.25m), 1) })); // 0.225 -> 0.22

        Assert.Equal(0.22m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(2.03m, result.FinalTotal);
    }

    [Fact]
    public void Rounding_HalfToEven_Up()
    {
        var engine = EngineFrom(Percent(10m));
        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 2.35m), 1) })); // 0.235 -> 0.24

        Assert.Equal(0.24m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(2.11m, result.FinalTotal);
    }

    // ---------------- интеграция / краевые случаи ----------------

    [Fact]
    public void FullCombination_ProducesExpectedBreakdown()
    {
        var engine = EngineFrom(
            ThreeForTwo("Книги"),
            Percent(10m, "Осенняя распродажа"),
            Fixed(500m, 3000m, "500 рублей от 3000"),
            Loyalty(5m, 30, "Лояльность"),
            FreeDelivery(3000m),
            Promo("SALE15", "percent", 15m, name: "Промокод SALE15", validUntil: new DateTime(2030, 12, 31)));

        var customer = new Customer { Id = "C-1", LastPurchaseDate = new DateTime(2024, 9, 19) };
        var order = OrderOf(new[]
        {
            Item(P("Книга A", 500m, "Книги"), 3),
            Item(P("Ноутбук", 4000m, "Техника"), 1)
        }, promo: "sale15", delivery: 300m, customer: customer, createdAt: new DateTime(2024, 10, 1));

        var result = engine.Calculate(order);

        Assert.Equal(5800m, result.BaseTotal);
        Assert.Equal(3537.50m, result.FinalTotal);
        Assert.Collection(result.AppliedDiscounts,
            d => { Assert.Equal("3 по цене 2", d.Name); Assert.Equal(500m, d.Amount); Assert.False(string.IsNullOrWhiteSpace(d.Reason)); },
            d => { Assert.Equal("Промокод SALE15", d.Name); Assert.Equal(750m, d.Amount); },
            d => { Assert.Equal("Лояльность", d.Name); Assert.Equal(212.50m, d.Amount); },
            d => { Assert.Equal("500 рублей от 3000", d.Name); Assert.Equal(500m, d.Amount); },
            d => { Assert.Equal("Бесплатная доставка", d.Name); Assert.Equal(300m, d.Amount); });
    }

    [Fact]
    public void EmptyCart_ReturnsZero()
    {
        var engine = EngineFrom(Percent(10m), FreeDelivery(0m));
        var result = engine.Calculate(OrderOf(Array.Empty<CartItem>()));

        Assert.Equal(0m, result.BaseTotal);
        Assert.Empty(result.AppliedDiscounts);
        Assert.Equal(0m, result.FinalTotal);
    }

    [Fact]
    public void InvalidQuantity_Throws()
    {
        var engine = EngineFrom(Percent(10m));
        var order = OrderOf(new[] { Item(P("X", 100m), 0) });

        Assert.Throws<ArgumentException>(() => engine.Calculate(order));
    }

    [Fact]
    public void Factory_UnknownType_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            DiscountRegistry.Instance.BuildFrom(new[] { new DiscountConfig { Type = "nope" } }));
    }

    [Fact]
    public void Factory_InvalidConfig_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            DiscountRegistry.Instance.BuildFrom(new[] { new DiscountConfig { Type = "fixed", Name = "Без value" } }));
    }

    // ---------------- расширяемость ----------------

    private sealed class TenPerItemCreator : IDiscountCreator
    {
        public string Type => "tenPerItem";
        public IDiscount Create(DiscountConfig config) => new TenPerItemDiscount(config.Name);
    }

    private sealed class TenPerItemDiscount : DiscountBase
    {
        public TenPerItemDiscount(string name) : base(name) { }
        public override DiscountStage Stage => DiscountStage.Fixed;

        public override AppliedDiscount? Apply(DiscountContext context)
        {
            if (context.ItemsTotal <= 0) return null;
            var baseAmount = context.ItemsTotal;
            var amount = Math.Min(Money.Round(10m * context.Order.Items.Sum(i => i.Quantity)), baseAmount);
            if (amount <= 0) return null;
            context.ReduceItems(amount);
            return new AppliedDiscount { Name = Name, Amount = amount, Reason = "10 за каждую единицу" };
        }
    }

    [Fact]
    public void Extension_NewDiscountType_WorksWithoutEngineChanges()
    {
        var factory = DiscountFactory.CreateDefault();
        factory.Register(new TenPerItemCreator());

        var engine = new PricingEngine(factory.CreateAll(new[]
        {
            new DiscountConfig { Type = "tenPerItem", Name = "10 за единицу" }
        }));

        var result = engine.Calculate(OrderOf(new[] { Item(P("X", 100m), 3) }));

        Assert.Equal(30m, Assert.Single(result.AppliedDiscounts).Amount);
        Assert.Equal(270m, result.FinalTotal);
    }
}
