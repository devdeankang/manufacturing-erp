#nullable enable
using PaperGreen.Application.Inventory;
using PaperGreen.Application.Sales;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.InventoryApi
{
    /// <summary>
    /// 재고 계산 입력값 조회
    /// opening / actual 은 inventory snapshot,
    /// ERP 판매량은 sales daily 저장소에서 가져온다.
    /// </summary>
    public sealed class InventoryCalculationSourceRepository : IInventoryCalculationSourceRepository
    {
        private readonly IInventoryCentralRepository _centralRepository;
        private readonly ISalesCentralRepository _salesCentralRepository;

        public InventoryCalculationSourceRepository(
            IInventoryCentralRepository centralRepository,
            ISalesCentralRepository salesCentralRepository)
        {
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
            _salesCentralRepository = salesCentralRepository ?? throw new ArgumentNullException(nameof(salesCentralRepository));
        }

        public Task<string?> GetItemNameAsync(
            string itemCode,
            CancellationToken ct = default)
        {
            // TODO:
            // 품목 마스터 조회 구조 또는 Import 매핑 구조가 준비되면 실제 품목명을 반환하도록 변경해야함
            // 현재는 fallback으로 itemCode를 그대로 사용함
            return Task.FromResult<string?>(itemCode);
        }

        public async Task<decimal?> GetOpeningStockQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            var targetDate = ResolveOpeningDate(baseDate).ToString("yyyy-MM-dd");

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

        private static DateOnly ResolveOpeningDate(DateOnly baseDate)
        {
            // 현재 정책:
            // 당일 계산의 기초재고는 전일 마감 재고를 사용
            return baseDate.AddDays(-1);
        }

        public Task<decimal> GetErpSalesQtyAsync(
             DateOnly baseDate,
             string whCd,
             string itemCode,
             CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(whCd))
                return Task.FromResult(0m);

            if (string.IsNullOrWhiteSpace(itemCode))
                return Task.FromResult(0m);

            // TODO:
            // 전일 판매량은 추후 판매현황 Excel/CSV Import 기능에서 sales_daily 저장소에 적재한 뒤 해당 저장소 조회로 연결할 예정
            // 현재는 sales/query API 및 Import 파이프라인이 아직 없으므로 0을 반환함
            _ = ResolveSalesDate(baseDate);

            return Task.FromResult(0m);
        }

        public Task<decimal> GetManualSalesDeductQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            // TODO :
            // ERP 미반영 판매분 수기 차감은 추후 판매 차감 저장 구조 또는 판매 Import 보정 구조에서 조회 예정
            // 현재는 저장 구조가 없으므로 0을 반환함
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

        private static DateOnly ResolveSalesDate(DateOnly baseDate)
        {
            return baseDate.AddDays(-1);    // 작일 판매 데이터 차감 (#35 현재 정책)
        }
    }
}