#nullable enable
using System.Collections.Generic;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public static class InventoryEntryTypeDisplayProvider
    {
        public static IReadOnlyList<InventoryEntryTypeDisplayItem> Items { get; } =
            new List<InventoryEntryTypeDisplayItem>
            {
                new InventoryEntryTypeDisplayItem
                {
                    Value = InventoryEntryType.OpeningStock,
                    DisplayName = "기초재고",
                    Description = "기준일 시작 시점의 재고를 입력합니다."
                },
                new InventoryEntryTypeDisplayItem
                {
                    Value = InventoryEntryType.ManualSalesDeduct,
                    DisplayName = "누락판매차감",
                    Description = "ERP 등에 아직 반영되지 않은 판매분을 차감합니다."
                },
                new InventoryEntryTypeDisplayItem
                {
                    Value = InventoryEntryType.StockAdjust,
                    DisplayName = "수기증감",
                    Description = "재고를 현장 판단에 따라 증가 또는 감소 보정합니다."
                },
                new InventoryEntryTypeDisplayItem
                {
                    Value = InventoryEntryType.ActualStock,
                    DisplayName = "실재고",
                    Description = "실사 후 확인한 실제 재고 수량으로 확정 입력합니다."
                }
            };
    }
}