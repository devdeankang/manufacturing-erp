#nullable enable
using PaperGreen.Domain.Inventory.Calculations;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Inventory.Services
{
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

            var facts = await _sourceRepository.GetDailyFactsAsync(baseDate, whCd, itemCode, ct)
                .ConfigureAwait(false);

            var itemName = !string.IsNullOrWhiteSpace(facts.ItemName)
                ? facts.ItemName!.Trim()
                : await _sourceRepository.GetItemNameAsync(baseDate, whCd, itemCode, ct).ConfigureAwait(false)
                    ?? itemCode;

            var openingStockQty = await _sourceRepository.GetOpeningStockQtyAsync(baseDate, whCd, itemCode, ct)
                .ConfigureAwait(false);

            if (!openingStockQty.HasValue && isInitialRegistration)
            {
                var closingBasisQty = facts.ActualStockQty ?? facts.CurrentSnapshotQty ?? 0m;
                openingStockQty = closingBasisQty
                                  + facts.ManualSalesDeductQty
                                  - facts.ManualStockAdjustQty;
            }

            var erpSalesQty = isInitialRegistration
                ? 0m
                : await _sourceRepository.GetErpSalesQtyAsync(baseDate, whCd, itemCode, ct).ConfigureAwait(false);

            var input = new InventoryDailyCalculationInput(
                baseDate: baseDate,
                warehouseCode: whCd,
                itemCode: itemCode,
                itemName: itemName,
                openingStockQty: openingStockQty ?? 0m,
                erpSalesQty: erpSalesQty,
                manualSalesDeductQty: facts.ManualSalesDeductQty,
                manualStockAdjustQty: facts.ManualStockAdjustQty,
                actualStockQty: facts.ActualStockQty,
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
                ManualStockAdjustQty = result.ManualStockAdjustQty,
                TotalSalesDeductQty = result.TotalSalesDeductQty,
                ExpectedStockQty = result.ExpectedStockQty,
                ActualStockQty = result.ActualStockQty,
                StockDifferenceQty = result.StockDifferenceQty,
                EstimatedProductionQty = result.EstimatedProductionQty,
                ClosingStockQty = result.ClosingStockQty,
                IsInitialRegistration = result.IsInitialRegistration,
                HasWarning = result.HasWarning,
                WarningMessage = result.WarningMessage
            };
        }
    }
}