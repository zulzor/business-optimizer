using System;
using System.Globalization;
using System.Windows.Data;

namespace BizOptimizer.App.Converters;

[ValueConversion(typeof(decimal), typeof(string))]
public class DecimalToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal decimalValue)
        {
            // Р ВРЎРѓР С—Р С•Р В»РЎРЉР В·РЎС“Р ВµР С РЎР‚РЎС“РЎРѓРЎРѓР С”РЎС“РЎР‹ Р С”РЎС“Р В»РЎРЉРЎвЂљРЎС“РЎР‚РЎС“ Р Т‘Р В»РЎРЏ Р С•РЎвЂљР С•Р В±РЎР‚Р В°Р В¶Р ВµР Р…Р С‘РЎРЏ РЎРѓ Р В·Р В°Р С—РЎРЏРЎвЂљР С•Р в„–
            var ruCulture = CultureInfo.GetCultureInfo("ru-RU");
            return decimalValue.ToString("G", ruCulture);
        }
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string stringValue)
        {
            // Р Р€Р В±Р С‘РЎР‚Р В°Р ВµР С Р С—РЎР‚Р С•Р В±Р ВµР В»РЎвЂ№
            stringValue = stringValue.Trim();
            
            if (string.IsNullOrEmpty(stringValue))
                return 0m;
            
            // Р СџРЎР‚Р С•Р В±РЎС“Р ВµР С Р С—Р В°РЎР‚РЎРѓР С‘РЎвЂљРЎРЉ РЎРѓ РЎР‚РЎС“РЎРѓРЎРѓР С”Р С•Р в„– Р С”РЎС“Р В»РЎРЉРЎвЂљРЎС“РЎР‚Р С•Р в„– (Р В·Р В°Р С—РЎРЏРЎвЂљР В°РЎРЏ Р С”Р В°Р С” РЎР‚Р В°Р В·Р Т‘Р ВµР В»Р С‘РЎвЂљР ВµР В»РЎРЉ)
            var ruCulture = CultureInfo.GetCultureInfo("ru-RU");
            if (decimal.TryParse(stringValue, NumberStyles.Any, ruCulture, out decimal result))
            {
                return result;
            }
            
            // Р вЂўРЎРѓР В»Р С‘ Р Р…Р Вµ Р С—Р С•Р В»РЎС“РЎвЂЎР С‘Р В»Р С•РЎРѓРЎРЉ, Р С—РЎР‚Р С•Р В±РЎС“Р ВµР С РЎРѓ Р С‘Р Р…Р Р†Р В°РЎР‚Р С‘Р В°Р Р…РЎвЂљР Р…Р С•Р в„– (РЎвЂљР С•РЎвЂЎР С”Р В° Р С”Р В°Р С” РЎР‚Р В°Р В·Р Т‘Р ВµР В»Р С‘РЎвЂљР ВµР В»РЎРЉ)
            if (decimal.TryParse(stringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
            {
                return result;
            }
        }
        return 0m;
    }
}

