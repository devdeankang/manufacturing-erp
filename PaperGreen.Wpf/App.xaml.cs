#nullable enable
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PaperGreen.Domain.Interfaces;
using PaperGreen.Infrastructure.ECount;
using System;
using System.Net;
using System.Net.Http;
using System.Windows;

namespace PaperGreen.Wpf;

public partial class App : Application
{
    public static IHost AppHost { get; private set; } = null!;

    public App()
    {
        AppHost = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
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
                    CompanyNo = Environment.GetEnvironmentVariable("PG_ECOUNT_COM_CODE") ?? "",
                    UserId = Environment.GetEnvironmentVariable("PG_ECOUNT_USER_ID") ?? "",
                    ApiCertKey = Environment.GetEnvironmentVariable("PG_ECOUNT_API_CERT_KEY") ?? "",
                    ZoneOverride = Environment.GetEnvironmentVariable("PG_ECOUNT_ZONE") // optional
                });

                services.AddSingleton<ECountSessionService>();

                services.AddTransient<MainWindow>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await AppHost.StartAsync();

        var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await AppHost.StopAsync();
        AppHost.Dispose();
        base.OnExit(e);
    }
}