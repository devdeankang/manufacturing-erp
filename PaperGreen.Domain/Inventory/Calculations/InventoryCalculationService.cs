#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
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
                    manualStockAdjustQty: 0m,
                    totalSalesDeductQty: 0m,
                    expectedStockQty: input.OpeningStockQty,
                    actualStockQty: actual,
                    stockDifferenceQty: 0m,
                    estimatedProductionQty: 0m,
                    closingStockQty: actual,
                    isInitialRegistration: true,
                    hasWarning: false,
                    warningMessage: null);
            }

            var totalSalesDeductQty = input.ErpSalesQty + input.ManualSalesDeductQty;
            var expectedStockQty = input.OpeningStockQty
                                   - totalSalesDeductQty
                                   + input.ManualStockAdjustQty;

            decimal? stockDifferenceQty = null;
            decimal? estimatedProductionQty = null;
            decimal closingStockQty = expectedStockQty;
            bool hasWarning = false;
            string? warningMessage = null;

            if (input.ActualStockQty.HasValue)
            {
                stockDifferenceQty = input.ActualStockQty.Value - expectedStockQty;
                estimatedProductionQty = stockDifferenceQty;
                closingStockQty = input.ActualStockQty.Value;

                if (stockDifferenceQty.Value < 0)
                {
                    hasWarning = true;
                    warningMessage = "실재고가 예상재고보다 작습니다. 판매 누락, 수기 차감 누락, 실재고 오입력을 확인하세요.";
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
                manualStockAdjustQty: input.ManualStockAdjustQty,
                totalSalesDeductQty: totalSalesDeductQty,
                expectedStockQty: expectedStockQty,
                actualStockQty: input.ActualStockQty,
                stockDifferenceQty: stockDifferenceQty,
                estimatedProductionQty: estimatedProductionQty,
                closingStockQty: closingStockQty,
                isInitialRegistration: false,
                hasWarning: hasWarning,
                warningMessage: warningMessage);
        }
    }
}