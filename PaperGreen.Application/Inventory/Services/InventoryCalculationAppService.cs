#nullable enable
using PaperGreen.Domain.Inventory.Calculations;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Inventory.Services
{
    /// <summary>
    /// 계산 입력값 조회 + Domain 계산 + DTO 변환 담당.
    /// </summary>
    public sealed class InventoryCalculationAppService
    {
        private readonly IInventoryCalculationSourceRepository _sourceRepository;
        private readonly InventoryCalculationService _calculationService;

        public InventoryCalculationAppService(
            IInventoryCalculationSourceRepository sourceRepository,
            InventoryCalculationService calculationService)
        {
            _sourceRepository = sourceRepository ?? throw new ArgumentNullException(nameof(sourceRepository));
            _calculationService = calculationService ?? throw new ArgumentNullException(nameof(calculationService));
        }

        public async Task<InventoryDailyCalculationDto> GetDailyCalculationAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            bool isInitialRegistration,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(whCd))
                throw new ArgumentException("whCd is required.", nameof(whCd));

            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("itemCode is required.", nameof(itemCode));

            whCd = whCd.Trim();
            itemCode = itemCode.Trim();

            var itemName = await _sourceRepository.GetItemNameAsync(itemCode, ct).ConfigureAwait(false)
                           ?? itemCode;

            var openingStockQty = await _sourceRepository.GetOpeningStockQtyAsync(baseDate, whCd, itemCode, ct)
                .ConfigureAwait(false) ?? 0m;

            var erpSalesQty = isInitialRegistration
                ? 0m
                : await _sourceRepository.GetErpSalesQtyAsync(baseDate, whCd, itemCode, ct).ConfigureAwait(false);

            var manualSalesDeductQty = isInitialRegistration
                ? 0m
                : await _sourceRepository.GetManualSalesDeductQtyAsync(baseDate, whCd, itemCode, ct).ConfigureAwait(false);

            var actualStockQty = await _sourceRepository.GetActualStockQtyAsync(baseDate, whCd, itemCode, ct)
                .ConfigureAwait(false);

            var input = new InventoryDailyCalculationInput(
                baseDate: baseDate,
                warehouseCode: whCd,
                itemCode: itemCode,
                itemName: itemName,
                openingStockQty: openingStockQty,
                erpSalesQty: erpSalesQty,
                manualSalesDeductQty: manualSalesDeductQty,
                actualStockQty: actualStockQty,
                isInitialRegistration: isInitialRegistration);

            var result = _calculationService.Calculate(input);

            return new InventoryDailyCalculationDto
            {
                BaseDate = result.BaseDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                WhCd = result.WarehouseCode,
                ItemCode = result.ItemCode,
                ItemName = result.ItemName,
                OpeningStockQty = result.OpeningStockQty,
                ErpSalesQty = result.ErpSalesQty,
                ManualSalesDeductQty = result.ManualSalesDeductQty,
                TotalSalesDeductQty = result.TotalSalesDeductQty,
                ExpectedStockQty = result.ExpectedStockQty,
                ActualStockQty = result.ActualStockQty,
                EstimatedProductionQty = result.EstimatedProductionQty,
                ClosingStockQty = result.ClosingStockQty,
                IsInitialRegistration = result.IsInitialRegistration,
                HasWarning = result.HasWarning,
                WarningMessage = result.WarningMessage
            };
        }
    }
}