#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Inventory
{
    public interface IInventoryErpProvider
    {
        string ProviderName { get; }

        Task<IReadOnlyList<InventorySnapshotItem>> GetInventorySnapshotAsync(
            DateOnly baseDate,
            IReadOnlyCollection<string>? locationCodes = null,
            IReadOnlyCollection<string>? productCodes = null,
            CancellationToken cancellationToken = default);

        Task<ErpHealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default);
    }

    public sealed record ErpHealthCheckResult(bool IsHealthy, string? Message = null, Exception? Exception = null);
}