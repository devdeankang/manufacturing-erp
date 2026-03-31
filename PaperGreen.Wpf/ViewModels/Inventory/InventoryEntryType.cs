#nullable enable

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public enum InventoryEntryType
    {
        OpeningStock = 0,
        ManualSalesDeduct = 1,
        StockAdjust = 2,
        ActualStock = 3
    }
}