using System.Globalization;

namespace BizOptimizer.Domain.Services;

public static class PricingService
{
    private static readonly HashSet<string> WeightOrVolumeUnits = new(StringComparer.OrdinalIgnoreCase)
    {
        "кг",
        "kg",
        "л",
        "l"
    };

    public static bool IsWeightOrVolume(string? unit)
    {
        if (string.IsNullOrWhiteSpace(unit))
        {
            return false;
        }

        return WeightOrVolumeUnits.Contains(unit.Trim());
    }

    public static decimal EffectivePrice(decimal basePrice, string unit, decimal coef)
    {
        return IsWeightOrVolume(unit) ? basePrice * coef : basePrice;
    }

    public static decimal CalcTotal(decimal qty, decimal unitPrice)
    {
        return decimal.Round(qty * unitPrice, 2, MidpointRounding.AwayFromZero);
    }

    public static bool TryParseDecimal(string? value, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = 0m;
            return false;
        }

        var normalized = value.Replace(',', '.');
        return decimal.TryParse(
            normalized,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out result);
    }
}
