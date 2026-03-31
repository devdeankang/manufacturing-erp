#nullable enable

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryEntryTypeDisplayItem
    {
        public InventoryEntryType Value { get; init; }
        public string DisplayName { get; init; } = "";
        public string Description { get; init; } = "";
    }
}