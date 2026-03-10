#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
    /// <summary>
    /// 1일 재고 계산에 필요한 입력값
    /// 저장 모델이 아니라 계산 재료(Fact) 모델
    /// </summary>
    public sealed class InventoryDailyCalculationInput
    {
        public DateOnly BaseDate { get; }
        public string WarehouseCode { get; }
        public string ItemCode { get; }
        public string ItemName { get; }

        /// <summary>
        /// 당일 계산 시작 시점의 재고
        /// 보통 전일 마감재고(= 전일 실재고가 있으면 실재고, 없으면 전일 예상재고)
        /// 최초 기준일에는 사용자가 등록한 초기 재고
        /// </summary>
        public decimal OpeningStockQty { get; }

        /// <summary>
        /// E-Count 동기화로 가져온 판매량
        /// 차감량으로 취급하므로 0 이상임
        /// </summary>
        public decimal ErpSalesQty { get; }

        /// <summary>
        /// ERP에 반영되지 않은 추가 수기 판매 차감량
        /// 차감량으로 취급하므로 0 이상임
        /// </summary>
        public decimal ManualSalesDeductQty { get; }

        /// <summary>
        /// 사용자가 입력한 실제 재고
        /// 아직 미입력 상태면 null
        /// </summary>
        public decimal? ActualStockQty { get; }

        /// <summary>
        /// 최초 기준일 등록 여부
        /// 최초 기준일은 판매/생산 계산을 하지 않음
        /// </summary>
        public bool IsInitialRegistration { get; }

        public InventoryDailyCalculationInput(
            DateOnly baseDate,
            string warehouseCode,
            string itemCode,
            string itemName,
            decimal openingStockQty,
            decimal erpSalesQty,
            decimal manualSalesDeductQty,
            decimal? actualStockQty,
            bool isInitialRegistration)
        {
            if (string.IsNullOrWhiteSpace(warehouseCode))
                throw new ArgumentException("WarehouseCode는 비어 있을 수 없습니다.", nameof(warehouseCode));

            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("ItemCode는 비어 있을 수 없습니다.", nameof(itemCode));

            if (string.IsNullOrWhiteSpace(itemName))
                throw new ArgumentException("ItemName은 비어 있을 수 없습니다.", nameof(itemName));

            if (openingStockQty < 0)
                throw new ArgumentOutOfRangeException(nameof(openingStockQty), "OpeningStockQty는 0 이상이어야 합니다.");

            if (erpSalesQty < 0)
                throw new ArgumentOutOfRangeException(nameof(erpSalesQty), "ErpSalesQty는 0 이상이어야 합니다.");

            if (manualSalesDeductQty < 0)
                throw new ArgumentOutOfRangeException(nameof(manualSalesDeductQty), "ManualSalesDeductQty는 0 이상이어야 합니다.");

            if (actualStockQty.HasValue && actualStockQty.Value < 0)
                throw new ArgumentOutOfRangeException(nameof(actualStockQty), "ActualStockQty는 0 이상이어야 합니다.");

            BaseDate = baseDate;
            WarehouseCode = warehouseCode.Trim();
            ItemCode = itemCode.Trim();
            ItemName = itemName.Trim();
            OpeningStockQty = openingStockQty;
            ErpSalesQty = erpSalesQty;
            ManualSalesDeductQty = manualSalesDeductQty;
            ActualStockQty = actualStockQty;
            IsInitialRegistration = isInitialRegistration;
        }
    }
}