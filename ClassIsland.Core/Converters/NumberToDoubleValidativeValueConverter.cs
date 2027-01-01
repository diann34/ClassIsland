using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace ClassIsland.Core.Converters;

public class NotNaNConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null)
        {
            return null;
        }

        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (underlying == typeof(decimal))
        {
            if (value is decimal dec)
            {
                return dec;
            }

            var asDouble = System.Convert.ToDouble(value, culture);
            if (!double.IsFinite(asDouble))
            {
                return null;
            }

            asDouble = Math.Clamp(asDouble, (double)decimal.MinValue, (double)decimal.MaxValue);
            return (decimal)asDouble;
        }

        return System.Convert.ChangeType(value, typeof(double), culture);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null)
        {
            return BindingOperations.DoNothing;
        }

        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (value is decimal dec)
        {
            if (underlying == typeof(decimal) || underlying == typeof(object))
            {
                return dec;
            }

            return System.Convert.ChangeType(dec, underlying, culture);
        }

        if (value is double d)
        {
            if (!double.IsFinite(d))
            {
                return BindingOperations.DoNothing;
            }

            if (underlying == typeof(double) || underlying == typeof(object))
            {
                return d;
            }

            return System.Convert.ChangeType(d, underlying, culture);
        }

        return System.Convert.ChangeType(value, underlying, culture);
    }

    private NotNaNConverter()
    {
    }

    public static NotNaNConverter Instance { get; } = new();
}
