using System;
using System.Globalization;
using System.Windows.Data;

namespace GasLogisticsSystem.Converters
{
    public class TypeToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string type)
            {
                if (type == "LegalEntity")
                    return "Юр. лицо";
                else if (type == "Individual")
                    return "Физ. лицо";
                else if (type == "BudgetOrganization")
                    return "Бюджетная";
                else
                    return type;
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BlockedToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isBlocked)
            {
                if (isBlocked)
                    return "Заблокирован";
                else
                    return "Активен";
            }
            return "Неизвестно";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RouteStatusToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                if (status == "Formed")
                    return "Сформирован";
                else if (status == "InProgress")
                    return "В пути";
                else if (status == "Completed")
                    return "Завершен";
                else if (status == "Cancelled")
                    return "Отменен";
                else
                    return status;
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}