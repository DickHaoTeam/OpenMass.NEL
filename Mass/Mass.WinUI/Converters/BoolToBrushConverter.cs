using System;
using Windows.UI;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Converters;

public class BoolToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        bool flag = default;
        int num;
        if (value is bool)
        {
            flag = (bool)value;
            num = 1;
        }
        else
        {
            num = 0;
        }

        if (((uint)num & (flag ? 1u : 0u)) != 0) return new SolidColorBrush(Color.FromArgb(byte.MaxValue, 34, 197, 94));
        return new SolidColorBrush(Color.FromArgb(byte.MaxValue, 156, 163, 175));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
