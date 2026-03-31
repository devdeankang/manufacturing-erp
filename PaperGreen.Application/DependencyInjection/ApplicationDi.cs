#nullable enable
using Microsoft.Extensions.DependencyInjection;
using PaperGreen.Application.CommonFiles.Services;
using PaperGreen.Application.Inventory.Import;
using PaperGreen.Application.Inventory.Services;
using PaperGreen.Application.Sales.Import;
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

            services.AddSingleton<CommonFileImportService>();
            services.AddSingleton<CommonFileExportService>();

            services.AddSingleton<FileModuleSmokeTestService>();
            services.AddSingleton<SalesDailyImportRowParser>();
            services.AddSingleton<OpeningStockImportRowParser>();

            return services;
        }
    }
}