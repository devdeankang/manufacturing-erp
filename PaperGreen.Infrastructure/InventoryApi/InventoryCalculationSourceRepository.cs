#nullable enable
using PaperGreen.Application.Inventory;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.InventoryApi
{
    /// <summary>
    /// 재고 계산에 필요한 입력값을 현재 중앙DB 조회 구조에서 읽어온다.
    /// 현재 단계에서는 snapshot 조회를 기반으로 opening / actual 을 가져오고,
    /// ERP 판매량 / 수기 판매 차감량은 아직 0으로 둔다.
    /// </summary>
    public sealed class InventoryCalculationSourceRepository : IInventoryCalculationSourceRepository
    {
        private readonly IInventoryCentralRepository _centralRepository;

        public InventoryCalculationSourceRepository(IInventoryCentralRepository centralRepository)
        {
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
        }

        public Task<string?> GetItemNameAsync(
            string itemCode,
            CancellationToken ct = default)
        {
            return Task.FromResult<string?>(itemCode);
        }

        public async Task<decimal?> GetOpeningStockQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            var targetDate = baseDate.AddDays(-1).ToString("yyyy-MM-dd");

            var rows = await _centralRepository.QueryAsync(
                dateFrom: targetDate,
                dateTo: targetDate,
                whCd: string.IsNullOrWhiteSpace(whCd) ? null : whCd,
                itemCode: string.IsNullOrWhiteSpace(itemCode) ? null : itemCode,
                ct: ct).ConfigureAwait(false);

            var row = rows.FirstOrDefault(x =>
                string.Equals(x.ItemCode, itemCode, StringComparison.OrdinalIgnoreCase));

            return row?.Qty;
        }

        public Task<decimal> GetErpSalesQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            // 아직 ERP 판매 Sync 조회 구조가 없으므로 0
            return Task.FromResult(0m);
        }

        public Task<decimal> GetManualSalesDeductQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            // 아직 ManualAdjust 로그를 집계하는 조회 API가 없으므로 0
            return Task.FromResult(0m);
        }

        public async Task<decimal?> GetActualStockQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            var targetDate = baseDate.ToString("yyyy-MM-dd");

            var rows = await _centralRepository.QueryAsync(
                dateFrom: targetDate,
                dateTo: targetDate,
                whCd: string.IsNullOrWhiteSpace(whCd) ? null : whCd,
                itemCode: string.IsNullOrWhiteSpace(itemCode) ? null : itemCode,
                ct: ct).ConfigureAwait(false);

            var row = rows.FirstOrDefault(x =>
                string.Equals(x.ItemCode, itemCode, StringComparison.OrdinalIgnoreCase));

            return row?.Qty;
        }
    }
}