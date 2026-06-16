using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SmartLightingSimulator.Models;

namespace SmartLightingSimulator.Converters;

public class BulbStateConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isOn)
        {
            return isOn ? new SolidColorBrush(Color.FromRgb(212, 160, 23)) : new SolidColorBrush(Color.FromRgb(85, 85, 85));
        }
        return new SolidColorBrush(Color.FromRgb(85, 85, 85));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class SensorStateConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double sensorValue)
        {
            return sensorValue > 0 ? new SolidColorBrush(Color.FromRgb(34, 197, 94)) : new SolidColorBrush(Color.FromRgb(148, 163, 184));
        }
        return new SolidColorBrush(Color.FromRgb(148, 163, 184));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class LogLevelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is LogLevel level)
        {
            return level switch
            {
                LogLevel.Info => new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                LogLevel.Warning => new SolidColorBrush(Color.FromRgb(245, 158, 11)),
                LogLevel.Error => new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                LogLevel.RuleTriggered => new SolidColorBrush(Color.FromRgb(139, 92, 246)),
                LogLevel.ActionExecuted => new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                LogLevel.SensorChanged => new SolidColorBrush(Color.FromRgb(14, 165, 233)),
                _ => new SolidColorBrush(Color.FromRgb(100, 116, 139))
            };
        }
        return new SolidColorBrush(Color.FromRgb(100, 116, 139));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
