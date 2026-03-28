#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Inventory
{
    public interface IInventoryCentralRepository
    {
        Task<IReadOnlyList<InventorySnapshotDto>> QueryAsync(
            string dateFrom,
            string dateTo,
            string? whCd = null,
            string? itemCode = null,
            CancellationToken ct = default);

        Task<ManualAdjustResultDto> ManualAdjustAsync(
            ManualAdjustCommandDto command,
            CancellationToken ct = default);

        Task<ActualStockResultDto> SaveActualStockAsync(
            ActualStockCommandDto command,
            CancellationToken ct = default);
    }
}