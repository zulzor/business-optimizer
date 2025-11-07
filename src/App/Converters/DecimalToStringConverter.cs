using System;
using System.Globalization;
using System.Windows.Data;

namespace BizOptimizer.App.Converters;

[ValueConversion(typeof(decimal), typeof(string))]
public class DecimalToStringConverter : IValueConverter
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal decimalValue)
        {
            // Show numbers in Russian locale (comma separator) so they match the UI expectations.
            return decimalValue.ToString("G", RuCulture);
        }

        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string text)
        {
            return 0m;
        }

        var normalized = text.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return 0m;
        }

        if (decimal.TryParse(normalized, NumberStyles.Any, RuCulture, out var result))
        {
            return result;
        }

        // Some inputs may come with dot separator — try invariant culture as a fallback.
        if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
        {
            return result;
        }

        return 0m;
    }
}
