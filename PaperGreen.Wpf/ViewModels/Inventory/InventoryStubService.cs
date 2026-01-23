using System;
using System.Collections.Generic;
using System.Globalization;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    // Stub Class
    public static class InventoryStubService
    {
        public static List<InventoryRow> GetRows(DateTime date, string? itemFilter)
        {
            var all = new List<InventoryRow>
            {
                new InventoryRow { Date = date.ToString("yyyyMMdd"), ItemName="A상품", ItemCode="A001", Qty=10 },
                new InventoryRow { Date = date.ToString("yyyyMMdd"), ItemName="B상품", ItemCode="B001", Qty=5 },
                new InventoryRow { Date = date.ToString("yyyyMMdd"), ItemName="C상품", ItemCode="C001", Qty=7 },
            };

            if (string.IsNullOrWhiteSpace(itemFilter) || itemFilter == "전체품목")
                return all;

            return all
                .Where(r =>
                    (r.ItemName?.Contains(itemFilter) ?? false) ||
                    (r.ItemCode?.Contains(itemFilter) ?? false))
                .ToList();
        }

        public static List<string> GetItemList()
        {
            return new List<string> { "160g 옆지 원단", "샘플 품목 A", "샘플 품목 B" };
        }
    }
}