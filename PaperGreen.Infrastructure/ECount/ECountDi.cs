//using Microsoft.Extensions.DependencyInjection;
//using PaperGreen.Domain.Interfaces;
//using PaperGreen.Infrastructure.ECount;

//public static class ECountDi
//{
//    public static IServiceCollection AddECount(this IServiceCollection services, ECountOptions options)
//    {
//        services.AddSingleton(options);

//        services.AddHttpClient<IECountClient, ECountClient>();

//        services.AddSingleton<ECountSessionService>();

//        return services;
//    }
//}