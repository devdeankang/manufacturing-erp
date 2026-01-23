using System;
using System.Globalization;
using System.Windows.Data;

namespace PaperGreen.Wpf.Converters
{
    public sealed class TagEqualsConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var tag = values.Length > 0 ? values[0]?.ToString() : null;
            var selected = values.Length > 1 ? values[1]?.ToString() : null;

            return !string.IsNullOrEmpty(tag)
                   && string.Equals(tag, selected, StringComparison.Ordinal);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}