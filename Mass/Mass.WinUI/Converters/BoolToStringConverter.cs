using System;
using Microsoft.UI.Xaml.Data;

namespace Mass.WinUI.Converters;

public class BoolToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (parameter is not string text) return string.Empty;
        var array = text.Split('|');
        if (array.Length != 2) return string.Empty;
        if (value is not bool || !(bool)value) return array[1];
        return array[0];
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
