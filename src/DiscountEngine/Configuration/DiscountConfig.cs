namespace DiscountEngine.Configuration;

/// <summary>Описание одной скидки из конфигурации (данные, а не код).</summary>
public sealed class DiscountConfig
{
    public string Type { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal? Value { get; init; }
    public decimal? Percent { get; init; }
    public decimal? Threshold { get; init; }
    public string? Category { get; init; }
    public int? Days { get; init; }
    public string? Code { get; init; }
    public string? Kind { get; init; }          // "percent" | "fixed" для промокода
    public bool Active { get; init; } = true;
    public DateTime? ValidUntil { get; init; }
}
