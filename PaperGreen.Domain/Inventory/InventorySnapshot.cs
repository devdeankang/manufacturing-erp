#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperGreen.Domain.Inventory
{
    public sealed class InventorySnapshot
    {
        public Guid Id { get; }
        public DateOnly BaseDate { get; }
        public string? WarehouseCode { get; }
        public DateTimeOffset CreatedAtUtc { get; }
        public string SourceSystem { get; }
        public string CorrelationId { get; }

        public IReadOnlyList<InventorySnapshotItem> Items { get; }

        public InventorySnapshot(
            Guid id,
            DateOnly baseDate,
            string? warehouseCode,
            DateTimeOffset createdAtUtc,
            string sourceSystem,
            string correlationId,
            IEnumerable<InventorySnapshotItem> items)
        {
            if (string.IsNullOrWhiteSpace(sourceSystem))
                throw new ArgumentException("SourceSystem은 비어 있을 수 없습니다.", nameof(sourceSystem));
            if (string.IsNullOrWhiteSpace(correlationId))
                throw new ArgumentException("CorrelationId는 비어 있을 수 없습니다.", nameof(correlationId));
            if (items is null)
                throw new ArgumentNullException(nameof(items));

            Id = id;
            BaseDate = baseDate;
            WarehouseCode = string.IsNullOrWhiteSpace(warehouseCode) ? null : warehouseCode.Trim();
            CreatedAtUtc = createdAtUtc;
            SourceSystem = sourceSystem.Trim();
            CorrelationId = correlationId.Trim();

            Items = items.ToList().AsReadOnly();
        }
    }
}