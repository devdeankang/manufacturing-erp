#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Inventory.Repositories
{
    public interface IInventorySnapshotRepository
    {
        Task SaveAsync(InventorySnapshot snapshot, CancellationToken ct = default);
        Task<InventorySnapshot?> GetAsync(Guid snapshotId, CancellationToken ct = default);
        Task<IReadOnlyList<InventorySnapshot>> GetByBaseDateAsync(DateOnly baseDate, CancellationToken ct = default);
        Task<InventorySnapshot?> GetLatestAsync(DateOnly baseDate, CancellationToken ct = default);
        Task<IReadOnlyList<InventorySnapshot>> GetRecentAsync(int take, CancellationToken ct = default);
    }
}