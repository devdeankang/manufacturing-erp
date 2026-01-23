using System;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public class InventoryEditLog
    {
        public DateTime EditedAt { get; set; }
        public string EditedAtText => EditedAt.ToString("yyyy-MM-dd HH:mm:ss");

        public int RowNo { get; set; }
        public string ItemName { get; set; } = "";
        public string ItemCode { get; set; } = "";

        public string Field { get; set; } = "";
        public string OldValue { get; set; } = "";
        public string NewValue { get; set; } = "";

        public bool WasManualRow { get; set; }
        public string SourceText => WasManualRow ? "수기" : "ERP";
    }
}