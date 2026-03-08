#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Windows.Data;

namespace PaperGreen.Wpf.Converters
{
    public class WarehouseCodeToNameConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return "";

            var options = values[0] as IEnumerable;
            var code = values[1]?.ToString()?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(code))
                return "";

            if (options == null)
                return "";

            foreach (var item in options)
            {
                if (item is InventoryWarehouseOption option &&
                    string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return option.Name ?? "";
                }
            }

            return "";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}