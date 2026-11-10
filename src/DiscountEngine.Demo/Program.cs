using System.Text.Encodings.Web;
using System.Text.Json;
using DiscountEngine.Configuration;
using DiscountEngine.Engine;
using DiscountEngine.Models;

// 1. Конфигурация — просто данные.
var configs = new List<DiscountConfig>
{
    new() { Type = "threeForTwo", Name = "3 по цене 2", Category = "Книги" },
    new() { Type = "percent", Name = "Осенняя распродажа", Value = 10 },
    new() { Type = "fixed", Name = "500 рублей от 3000", Value = 500, Threshold = 3000 },
    new() { Type = "loyalty", Name = "Лояльность", Percent = 5, Days = 30 },
    new() { Type = "freeDelivery", Name = "Бесплатная доставка", Threshold = 3000 },
    new()
    {
        Type = "promo", Name = "Промокод SALE15", Code = "SALE15",
        Kind = "percent", Value = 15, Active = true, ValidUntil = new DateTime(2030, 12, 31)
    }
};

// 2. Собираем стратегии через синглтон-реестр.
var strategies = DiscountRegistry.Instance.BuildFrom(configs);

// 3. Движок получает уже готовый список стратегий.
var engine = new PricingEngine(strategies);

// 4. Заказ.
var order = new Order
{
    Id = "ORD-1",
    Customer = new Customer
    {
        Id = "C-1",
        LastPurchaseDate = new DateTime(2024, 9, 19), // 12 дней назад
        IsFirstOrder = false
    },
    CreatedAt = new DateTime(2024, 10, 1),
    PromoCode = "sale15", // специально в нижнем регистре — проверяем регистронезависимость
    DeliveryCost = 300m,
    Items = new List<CartItem>
    {
        new() { Product = new Product { Id = "B1", Name = "Книга A", BasePrice = 500m, Category = "Книги" }, Quantity = 3 },
        new() { Product = new Product { Id = "L1", Name = "Ноутбук", BasePrice = 4000m, Category = "Техника" }, Quantity = 1 }
    }
};

// 5. Считаем.
var result = engine.Calculate(order);

// 6. Печатаем breakdown.
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Чтобы русские буквы не превращались в кракозябры
};

Console.WriteLine(JsonSerializer.Serialize(result, jsonOptions));
Console.WriteLine();
Console.WriteLine($"Итого к оплате: {result.FinalTotal:0.00}");
