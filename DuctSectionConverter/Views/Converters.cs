using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace DuctSectionConverter.Views
{
    public class BoolToBrushConverter : IValueConverter
    {
        private static readonly SolidColorBrush PositiveBrush
            = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x27, 0xAE, 0x60));
        private static readonly SolidColorBrush NegativeBrush
            = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE7, 0x4C, 0x3C));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? PositiveBrush : NegativeBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
