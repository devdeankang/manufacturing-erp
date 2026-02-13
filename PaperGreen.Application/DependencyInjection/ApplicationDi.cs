#nullable enable
using Microsoft.Extensions.DependencyInjection;
using PaperGreen.Application.Inventory.Services;

namespace PaperGreen.Application.DependencyInjection
{
    public static class ApplicationDi
    {
        public static IServiceCollection AddPaperGreenApplication(this IServiceCollection services)
        {
            services.AddTransient<InventorySyncPersistenceService>();
            return services;
        }
    }
}
