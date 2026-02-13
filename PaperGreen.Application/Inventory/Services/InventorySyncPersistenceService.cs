#nullable enable
using PaperGreen.Domain.Inventory;
using PaperGreen.Domain.Inventory.Repositories;
using PaperGreen.Domain.Inventory.Sync;
using PaperGreen.Domain.Sync;
using PaperGreen.Domain.Sync.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Inventory.Services
{
    public sealed class InventorySyncPersistenceService
    {
        private readonly IInventorySnapshotRepository _snapshotRepo;
        private readonly ISyncLogRepository _syncLogRepo;

        public InventorySyncPersistenceService(
            IInventorySnapshotRepository snapshotRepo,
            ISyncLogRepository syncLogRepo)
        {
            _snapshotRepo = snapshotRepo ?? throw new ArgumentNullException(nameof(snapshotRepo));
            _syncLogRepo = syncLogRepo ?? throw new ArgumentNullException(nameof(syncLogRepo));
        }

        public async Task<PersistResult> PersistAsync(
            InventorySyncPlan plan,
            IReadOnlyCollection<InventoryRecord> finalLocal,
            string sourceSystem,
            DateOnly baseDate,
            string? warehouseCode,
            bool isForced,
            string? worker,
            CancellationToken ct = default)
        {
            if (plan is null) throw new ArgumentNullException(nameof(plan));
            if (finalLocal is null) throw new ArgumentNullException(nameof(finalLocal));
            if (string.IsNullOrWhiteSpace(sourceSystem))
                throw new ArgumentException("sourceSystem is required.", nameof(sourceSystem));

            ct.ThrowIfCancellationRequested();

            var correlationId = Guid.NewGuid().ToString("N");
            var started = SyncLog.Started(correlationId, sourceSystem.Trim(), baseDate, isForced, worker);

            await _syncLogRepo.AppendAsync(started, ct).ConfigureAwait(false);

            try
            {
                var snapshotId = Guid.NewGuid();
                var locationCode = string.IsNullOrWhiteSpace(warehouseCode) ? "DEFAULT" : warehouseCode.Trim();
                var items = finalLocal
                    .Where(r => r.Key.BaseDate == baseDate)
                    .Select(r => new InventorySnapshotItem(
                        key: new InventorySnapshotKey(
                            baseDate: r.Key.BaseDate,
                            locationCode: locationCode,
                            productCode: r.Key.ItemCode),
                        productName: r.ItemName,
                        quantity: r.Quantity,
                        sourceSystem: sourceSystem.Trim(),
                        syncedAtUtc: DateTimeOffset.UtcNow,
                        unit: null,
                        reservedQuantity: null,
                        note: r.Note))
                    .ToList();

                var snapshot = new InventorySnapshot(
                    id: snapshotId,
                    baseDate: baseDate,
                    warehouseCode: warehouseCode,
                    createdAtUtc: DateTimeOffset.UtcNow,
                    sourceSystem: sourceSystem.Trim(),
                    correlationId: correlationId,
                    items: items);

                await _snapshotRepo.SaveAsync(snapshot, ct).ConfigureAwait(false);

                var finished = started.FinishSuccess(
                    applyCount: plan.Apply.Count,
                    conflictCount: plan.Conflicts.Count,
                    excludedCount: plan.Excluded.Count,
                    message: "SyncPlan persisted (InMemory).");

                await _syncLogRepo.AppendAsync(finished, ct).ConfigureAwait(false);

                return new PersistResult(correlationId, snapshotId, SyncStatus.Succeeded);
            }
            catch (Exception ex)
            {
                var failed = started.FinishFailed(ex.Message, "Persist failed.");
                await _syncLogRepo.AppendAsync(failed, ct).ConfigureAwait(false);

                return new PersistResult(correlationId, null, SyncStatus.Failed);
            }
        }
    }

    public sealed record PersistResult(string CorrelationId, Guid? SnapshotId, SyncStatus Status);
}