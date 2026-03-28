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
    /// ERP 판매량은 sales daily 저장소 또는 API 계산소스에서 가져온다.
    /// </summary>
    public sealed class InventoryCalculationSourceRepository : IInventoryCalculationSourceRepository
    {
        private readonly IInventoryCentralRepository _centralRepository;
        private readonly ISalesCentralRepository _salesCentralRepository;
        private readonly InventoryApiClient _api;

        public InventoryCalculationSourceRepository(
            IInventoryCentralRepository centralRepository,
            ISalesCentralRepository salesCentralRepository,
            InventoryApiClient api)
        {
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
            _salesCentralRepository = salesCentralRepository ?? throw new ArgumentNullException(nameof(salesCentralRepository));
            _api = api ?? throw new ArgumentNullException(nameof(api));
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

            _ = ResolveSalesDate(baseDate);

            // TODO:
            // 추후 sales_daily 저장소 또는 E-Count 판매동기화 데이터와 연결
            return Task.FromResult(0m);
        }

        public async Task<InventoryDailyFactsDto> GetDailyFactsAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(whCd))
                return new InventoryDailyFactsDto();

            if (string.IsNullOrWhiteSpace(itemCode))
                return new InventoryDailyFactsDto();

            var req = new
            {
                base_date = baseDate.ToString("yyyy-MM-dd"),
                wh_cd = whCd,
                item_code = itemCode
            };

            var res = await _api.PostAsync<InventoryDailyFactsDto>(
                "/inventory/calculation-source",
                req,
                ct).ConfigureAwait(false);

            return res ?? new InventoryDailyFactsDto();
        }

        private static DateOnly ResolveOpeningDate(DateOnly baseDate)
        {
            return baseDate.AddDays(-1);
        }

        private static DateOnly ResolveSalesDate(DateOnly baseDate)
        {
            return baseDate.AddDays(-1);
        }
    }
}