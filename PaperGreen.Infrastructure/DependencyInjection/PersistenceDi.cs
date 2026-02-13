#nullable enable
using Microsoft.Extensions.DependencyInjection;
using PaperGreen.Domain.Inventory.Repositories;
using PaperGreen.Domain.Sync.Repositories;
using PaperGreen.Infrastructure.Persistence.InMemory;

namespace PaperGreen.Infrastructure.DependencyInjection
{
    public static class PersistenceDi
    {
        public static IServiceCollection AddPaperGreenInMemoryPersistence(this IServiceCollection services)
        {
            services.AddSingleton<IInventorySnapshotRepository, InMemoryInventorySnapshotRepository>();
            services.AddSingleton<ISyncLogRepository, InMemorySyncLogRepository>();
            return services;
        }
    }
}