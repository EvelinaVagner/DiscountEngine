# Discount Engine — движок расчёта скидок

Учебный проект: расширяемый механизм скидок для маркетплейса.
Ядро расчёта не знает конкретных акций — только абстракцию `IDiscount`.

## Запуск

```bash
dotnet restore
dotnet build
dotnet test                                  # все тесты
dotnet run --project src/DiscountEngine.Demo # демо
Структура
src/DiscountEngine/Models — Product, CartItem, Customer, Order, AppliedDiscount, PricingResult

src/DiscountEngine/Discounts — IDiscount, DiscountContext, 7 стратегий

src/DiscountEngine/Configuration — DiscountConfig, создатели, DiscountFactory, синглтон DiscountRegistry

src/DiscountEngine/Engine/PricingEngine.cs — оркестратор

src/DiscountEngine.Demo — демо

tests/DiscountEngine.Tests — xUnit-тесты
Схема классов (кратко)
text
PricingEngine ──uses──> IDiscount
     │                     ▲
     │                     ├── PercentDiscount
     │                     ├── FixedDiscount
     │                     ├── ThreeForTwoDiscount
     │                     ├── LoyaltyDiscount
     │                     ├── FirstOrderDiscount
     │                     ├── FreeDeliveryDiscount
     │                     └── PromoCodeDiscount
     │
     └──uses──> DiscountContext (заказ, текущие суммы, breakdown, промокод)

DiscountRegistry (Singleton) ──holds──> DiscountFactory ──holds──> IDiscountCreator[]
Порядок применения скидок
Quantity — «3 по цене 2» (все такие скидки, в порядке конфигурации).

Percent:

Сравниваются: все обычные процентные скидки (в порядке конфигурации) против процентного промокода.
Победитель — большая выгода; при равенстве побеждает промокод.
Затем применяются лояльность и первый заказ (в порядке конфигурации). Они комбинируются с победителем.
Fixed — обычные фиксированные в порядке конфигурации, затем фиксированный промокод (если он есть).

FreeDelivery — проверяется по текущей (уже уменьшенной) сумме товаров.

Внутри каждой стадии каждая следующая скидка считается от уже уменьшенной суммы.
«3 по цене 2»
Товары одной категории рассматриваются вместе. Бесплатных единиц = floor(количество / 3).
Это самые дешёвые единицы категории (что эквивалентно оптимальной разбивке на тройки).
Округление
Банковское (half to even) до копеек:

csharp
Math.Round(value, 2, MidpointRounding.ToEven)
Момент округления: каждый размер скидки округляется сразу при расчёте;
текущие суммы хранятся с 2 знаками; baseTotal и finalTotal округляются так же.
Промокоды
Сравнение кодов: Trim() + StringComparison.OrdinalIgnoreCase.

Один код применяется не более одного раза за расчёт.

Срок действия включителен: createdAt.Date <= validUntil.Date.

Active = false → не применяется.

Неизвестный код → промо-стратегия просто не находится, обычные скидки работают как обычно.

Процентный промокод конкурирует с обычной процентной скидкой; фиксированный — нет.
Расширение новым типом скидки
Новый класс-стратегия : DiscountBase (переопределить Stage и Apply).

Новый создатель : IDiscountCreator.

factory.Register(new MyCreator()) (или зарегистрировать в DiscountRegistry).

PricingEngine при этом не меняется.

