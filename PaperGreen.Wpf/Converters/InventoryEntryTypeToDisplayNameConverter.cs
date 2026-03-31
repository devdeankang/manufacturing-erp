#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Globalization;
using System.Linq;
using System.Windows.Data;

namespace PaperGreen.Wpf.Converters
{
    public sealed class InventoryEntryTypeToDisplayNameConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is InventoryEntryType entryType)
            {
                var item = InventoryEntryTypeDisplayProvider.Items.FirstOrDefault(x => x.Value == entryType);
                if (item != null)
                    return item.DisplayName;
            }

            return value?.ToString() ?? "";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var text = (value?.ToString() ?? "").Trim();

            var item = InventoryEntryTypeDisplayProvider.Items
                .FirstOrDefault(x => string.Equals(x.DisplayName, text, StringComparison.OrdinalIgnoreCase));

            if (item != null)
                return item.Value;

            return Binding.DoNothing;
        }
    }
}