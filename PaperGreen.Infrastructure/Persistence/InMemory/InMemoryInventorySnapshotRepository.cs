#nullable enable
using PaperGreen.Domain.Inventory;
using PaperGreen.Domain.Inventory.Repositories;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.Persistence.InMemory
{
    public sealed class InMemoryInventorySnapshotRepository : IInventorySnapshotRepository
    {
        private readonly ConcurrentDictionary<Guid, InventorySnapshot> _byId = new();

        public Task SaveAsync(InventorySnapshot snapshot, CancellationToken ct = default)
        {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            ct.ThrowIfCancellationRequested();

            _byId[snapshot.Id] = snapshot;
            return Task.CompletedTask;
        }

        public Task<InventorySnapshot?> GetAsync(Guid snapshotId, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            _byId.TryGetValue(snapshotId, out var s);
            return Task.FromResult(s);
        }

        public Task<IReadOnlyList<InventorySnapshot>> GetByBaseDateAsync(DateOnly baseDate, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var list = _byId.Values
                .Where(x => x.BaseDate == baseDate)
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToList()
                .AsReadOnly();

            return Task.FromResult((IReadOnlyList<InventorySnapshot>)list);
        }

        public async Task<InventorySnapshot?> GetLatestAsync(DateOnly baseDate, CancellationToken ct = default)
        {
            var list = await GetByBaseDateAsync(baseDate, ct).ConfigureAwait(false);
            return list.Count == 0 ? null : list[0];
        }

        public Task<IReadOnlyList<InventorySnapshot>> GetRecentAsync(int take, CancellationToken ct = default)
        {
            if (take <= 0) throw new ArgumentOutOfRangeException(nameof(take));
            ct.ThrowIfCancellationRequested();

            var list = _byId.Values
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(take)
                .ToList()
                .AsReadOnly();

            return Task.FromResult((IReadOnlyList<InventorySnapshot>)list);
        }
    }
}