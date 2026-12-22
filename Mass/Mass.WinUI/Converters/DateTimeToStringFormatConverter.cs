using System;
using Microsoft.UI.Xaml.Data;

namespace Mass.WinUI.Converters;

public class DateTimeToStringFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (parameter is not string format) return string.Empty;
        if (value is DateTimeOffset dateTimeOffset) return dateTimeOffset.ToString(format);
        if (value is DateTime dateTime) return dateTime.ToString(format);
        return "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
