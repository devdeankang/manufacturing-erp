#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
    /// <summary>
    /// 재고 계산 규칙을 담당하는 Domain Service
    /// DB/API/UI에 의존하지 않음
    /// </summary>
    public sealed class InventoryCalculationService
    {
        public InventoryDailyCalculationResult Calculate(InventoryDailyCalculationInput input)
        {
            if (input is null)
                throw new ArgumentNullException(nameof(input));

            if (input.IsInitialRegistration)
            {
                var actual = input.ActualStockQty ?? input.OpeningStockQty;

                return new InventoryDailyCalculationResult(
                    baseDate: input.BaseDate,
                    warehouseCode: input.WarehouseCode,
                    itemCode: input.ItemCode,
                    itemName: input.ItemName,
                    openingStockQty: input.OpeningStockQty,
                    erpSalesQty: 0m,
                    manualSalesDeductQty: 0m,
                    totalSalesDeductQty: 0m,
                    expectedStockQty: input.OpeningStockQty,
                    actualStockQty: actual,
                    estimatedProductionQty: 0m,
                    closingStockQty: actual,
                    isInitialRegistration: true,
                    hasWarning: false,
                    warningMessage: null);
            }

            var totalSalesDeductQty = input.ErpSalesQty + input.ManualSalesDeductQty;
            var expectedStockQty = input.OpeningStockQty - totalSalesDeductQty;

            decimal? estimatedProductionQty = null;
            decimal closingStockQty = expectedStockQty;
            bool hasWarning = false;
            string? warningMessage = null;

            if (input.ActualStockQty.HasValue)
            {
                estimatedProductionQty = input.ActualStockQty.Value - expectedStockQty;
                closingStockQty = input.ActualStockQty.Value;

                if (estimatedProductionQty.Value < 0)
                {
                    hasWarning = true;
                    warningMessage = "생산량이 음수로 계산되었습니다. 판매 누락, 실재고 오입력, 기초재고 오류 여부를 확인하세요.";
                }
            }
            else if (expectedStockQty < 0)
            {
                hasWarning = true;
                warningMessage = "예상재고가 음수입니다. 판매량 또는 기초재고 데이터를 확인하세요.";
            }

            return new InventoryDailyCalculationResult(
                baseDate: input.BaseDate,
                warehouseCode: input.WarehouseCode,
                itemCode: input.ItemCode,
                itemName: input.ItemName,
                openingStockQty: input.OpeningStockQty,
                erpSalesQty: input.ErpSalesQty,
                manualSalesDeductQty: input.ManualSalesDeductQty,
                totalSalesDeductQty: totalSalesDeductQty,
                expectedStockQty: expectedStockQty,
                actualStockQty: input.ActualStockQty,
                estimatedProductionQty: estimatedProductionQty,
                closingStockQty: closingStockQty,
                isInitialRegistration: false,
                hasWarning: hasWarning,
                warningMessage: warningMessage);
        }
    }
}