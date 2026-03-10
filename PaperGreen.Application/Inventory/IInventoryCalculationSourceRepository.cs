#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Inventory
{
    public interface IInventoryCalculationSourceRepository
    {
        Task<string?> GetItemNameAsync(
            string itemCode,
            CancellationToken ct = default);

        Task<decimal?> GetOpeningStockQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default);

        Task<decimal> GetErpSalesQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default);

        Task<decimal> GetManualSalesDeductQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default);

        Task<decimal?> GetActualStockQtyAsync(
            DateOnly baseDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default);
    }
}