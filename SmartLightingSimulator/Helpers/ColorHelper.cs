using System.Windows.Media;

namespace SmartLightingSimulator.Helpers;

public static class ColorHelper
{
    public static SolidColorBrush FromHex(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        return new SolidColorBrush(color);
    }

    public static SolidColorBrush Blue => FromHex("#3B82F6");
    public static SolidColorBrush BlueDark => FromHex("#2563EB");
    public static SolidColorBrush Gray => FromHex("#64748B");
    public static SolidColorBrush GrayDark => FromHex("#475569");
    public static SolidColorBrush GrayLight => FromHex("#CBD5E1");
    public static SolidColorBrush Success => FromHex("#10B981");
    public static SolidColorBrush SuccessDark => FromHex("#059669");
    public static SolidColorBrush Danger => FromHex("#EF4444");
    public static SolidColorBrush DangerDark => FromHex("#DC2626");
    public static SolidColorBrush Warning => FromHex("#F59E0B");
    public static SolidColorBrush Transparent => Brushes.Transparent;
    public static SolidColorBrush White => Brushes.White;
    public static SolidColorBrush DimGray => Brushes.DimGray;
}
