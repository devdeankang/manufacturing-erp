using System;
using System.Globalization;
using System.Windows.Data;

namespace PaperGreen.Wpf.Converters
{
    public sealed class NavSelectedConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2) return false;

            var tag = values[0]?.ToString();
            var selected = values[1]?.ToString();

            if (string.IsNullOrWhiteSpace(tag) || string.IsNullOrWhiteSpace(selected))
                return false;

            return string.Equals(tag, selected, StringComparison.OrdinalIgnoreCase);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}