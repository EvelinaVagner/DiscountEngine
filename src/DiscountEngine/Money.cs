namespace DiscountEngine;

/// <summary>Единая точка округления денег: банковское округление до копеек (half to even).</summary>
public static class Money
{
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.ToEven);
}
