using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace GasLogisticsSystem.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                if (status == "New")
                    return new SolidColorBrush(Color.FromRgb(52, 152, 219));      // Синий
                else if (status == "Confirmed")
                    return new SolidColorBrush(Color.FromRgb(46, 204, 113));      // Зеленый
                else if (status == "UnderReview")
                    return new SolidColorBrush(Color.FromRgb(241, 196, 15));      // Желтый
                else if (status == "InRoute")
                    return new SolidColorBrush(Color.FromRgb(155, 89, 182));      // Фиолетовый
                else if (status == "Completed")
                    return new SolidColorBrush(Color.FromRgb(46, 204, 113));      // Зеленый
                else if (status == "Cancelled")
                    return new SolidColorBrush(Color.FromRgb(231, 76, 60));       // Красный
                else
                    return new SolidColorBrush(Color.FromRgb(149, 165, 166));     // Серый
            }
            return new SolidColorBrush(Color.FromRgb(149, 165, 166));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}