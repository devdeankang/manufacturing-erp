#nullable enable
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PaperGreen.Application.DependencyInjection;
using PaperGreen.Application.Inventory;
using PaperGreen.Application.Sales;
using PaperGreen.Domain.Interfaces;
using PaperGreen.Domain.Inventory;
using PaperGreen.Infrastructure.DependencyInjection;
using PaperGreen.Infrastructure.ECount;
using PaperGreen.Infrastructure.ECount.InventoryBalance;
using PaperGreen.Infrastructure.ECount.Sales;
using PaperGreen.Infrastructure.InventoryApi;
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Net;
using System.Net.Http;
using System.Windows;

namespace PaperGreen.Wpf;

public partial class App : System.Windows.Application
{
    public static IHost AppHost { get; private set; } = null!;

    public App()
    {
        AppHost = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                services.AddLogging(builder =>
                {
                    builder.AddDebug();
                    builder.AddConsole();
                });

                var companyNo = Environment.GetEnvironmentVariable("PG_ECOUNT_COM_CODE");
                var userId = Environment.GetEnvironmentVariable("PG_ECOUNT_USER_ID");
                var apiCertKey = Environment.GetEnvironmentVariable("PG_ECOUNT_API_CERT_KEY");
                var zoneOverride = Environment.GetEnvironmentVariable("PG_ECOUNT_ZONE");

                var envText = Environment.GetEnvironmentVariable("PG_ECOUNT_ENV");
                var env = string.Equals(envText?.Trim(), "test", StringComparison.OrdinalIgnoreCase)
                    ? ECountEnvironment.Test
                    : ECountEnvironment.Prod;

                System.Diagnostics.Debug.WriteLine($"[ENV] PG_ECOUNT_COM_CODE = '{companyNo}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_ECOUNT_USER_ID = '{userId}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_ECOUNT_API_CERT_KEY = '{apiCertKey}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_ECOUNT_ZONE = '{zoneOverride}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_ECOUNT_ENV = '{envText}' => {env}");

                if (string.IsNullOrWhiteSpace(companyNo))
                    throw new InvalidOperationException("환경변수 PG_ECOUNT_COM_CODE 가 설정되어 있지 않습니다.");

                if (string.IsNullOrWhiteSpace(userId))
                    throw new InvalidOperationException("환경변수 PG_ECOUNT_USER_ID 가 설정되어 있지 않습니다.");

                if (string.IsNullOrWhiteSpace(apiCertKey))
                    throw new InvalidOperationException("환경변수 PG_ECOUNT_API_CERT_KEY 가 설정되어 있지 않습니다.");

                services.AddSingleton(new CookieContainer());

                services.AddHttpClient<IECountClient, ECountClient>()
                    .ConfigurePrimaryHttpMessageHandler(sp =>
                    {
                        var cookieContainer = sp.GetRequiredService<CookieContainer>();

                        return new HttpClientHandler
                        {
                            UseCookies = true,
                            CookieContainer = cookieContainer,
                            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
                        };
                    });

                services.AddSingleton(new ECountOptions
                {
                    Environment = env,
                    CompanyNo = companyNo.Trim(),
                    UserId = userId.Trim(),
                    ApiCertKey = apiCertKey.Trim(),
                    Zone = string.IsNullOrWhiteSpace(zoneOverride)
                        ? null
                        : zoneOverride.Trim()
                });

                services.AddSingleton<IECountSessionService, ECountSessionService>();
                services.AddSingleton<IInventoryErpProvider, ECountInventoryErpProvider>();

                services.AddPaperGreenApplication();
                services.AddPaperGreenInMemoryPersistence();

                var invApiBaseUrl = Environment.GetEnvironmentVariable("PG_INVENTORY_API_BASEURL");
                var internalToken = Environment.GetEnvironmentVariable("PG_INTERNAL_TOKEN");
                var timeoutText = Environment.GetEnvironmentVariable("PG_INVENTORY_API_TIMEOUT_SECONDS");

                System.Diagnostics.Debug.WriteLine($"[ENV] PG_INVENTORY_API_BASEURL = '{invApiBaseUrl}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_INVENTORY_API_TIMEOUT_SECONDS = '{timeoutText}'");
                System.Diagnostics.Debug.WriteLine($"[ENV] PG_INTERNAL_TOKEN = '{(string.IsNullOrWhiteSpace(internalToken) ? "(empty)" : "(set)")}'");

                if (string.IsNullOrWhiteSpace(invApiBaseUrl))
                    throw new InvalidOperationException("환경변수 PG_INVENTORY_API_BASEURL 이 설정되어 있지 않습니다.");

                if (string.IsNullOrWhiteSpace(internalToken))
                    throw new InvalidOperationException("환경변수 PG_INTERNAL_TOKEN 이 설정되어 있지 않습니다.");

                var timeoutSeconds = 60;
                if (!string.IsNullOrWhiteSpace(timeoutText) &&
                    int.TryParse(timeoutText.Trim(), out var parsed) &&
                    parsed > 0)
                {
                    timeoutSeconds = parsed;
                }

                services.AddSingleton(new InventoryApiOptions
                {
                    BaseUrl = invApiBaseUrl.Trim().TrimEnd('/'),
                    InternalToken = internalToken.Trim(),
                    TimeoutSeconds = timeoutSeconds
                });

                services.AddHttpClient<InventoryApiClient>((sp, http) =>
                {
                    var opt = sp.GetRequiredService<InventoryApiOptions>();
                    http.Timeout = TimeSpan.FromSeconds(opt.TimeoutSeconds);
                });

                services.AddSingleton<IInventoryCentralRepository, InventoryCentralRepository>();
                services.AddSingleton<IInventoryCalculationSourceRepository, InventoryCalculationSourceRepository>();
                services.AddSingleton<ISalesCentralRepository, SalesCentralRepository>();
                //services.AddSingleton<ISalesErpProvider, ECountSalesErpProvider>();

                services.AddSingleton<InventoryWorkflowContext>();
                services.AddSingleton<InventoryMainViewModel>();
                services.AddSingleton<InventoryManualInputViewModel>();
                services.AddSingleton<InventoryCalculationViewModel>();

                services.AddTransient<MainWindow>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        try
        {
            await AppHost.StartAsync();

            var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.ToString(),
                "PaperGreen 시작 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown();
        }

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await AppHost.StopAsync();
        AppHost.Dispose();
        base.OnExit(e);
    }
}