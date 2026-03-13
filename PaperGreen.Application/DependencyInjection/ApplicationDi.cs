#nullable enable
using Microsoft.Extensions.DependencyInjection;
using PaperGreen.Application.Inventory.Services;
using PaperGreen.Application.Sales.Services;
using PaperGreen.Domain.Inventory.Calculations;

namespace PaperGreen.Application.DependencyInjection
{
    public static class ApplicationDi
    {
        public static IServiceCollection AddPaperGreenApplication(this IServiceCollection services)
        {
            services.AddTransient<InventorySyncPersistenceService>();

            services.AddSingleton<InventoryCalculationService>();
            services.AddSingleton<InventoryCalculationAppService>();
            //services.AddSingleton<SalesSyncAppService>();

            return services;
        }
    }
}