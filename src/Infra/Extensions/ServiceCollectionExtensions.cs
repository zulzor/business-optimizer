using BizOptimizer.Domain.Utilities;
using BizOptimizer.Infra.Seed;
using BizOptimizer.Infra.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BizOptimizer.Infra.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBizOptimizerInfra(
        this IServiceCollection services,
        string databaseUrl,
        Action<DbContextOptionsBuilder>? optionsBuilder = null)
    {
        services.AddDbContext<BizoptDbContext>(options =>
        {
            var connectionString = DatabaseUrlUtility.BuildMySqlConnectionString(databaseUrl);
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            optionsBuilder?.Invoke(options);
        });

        services.AddScoped<ProductService>();
        services.AddScoped<ExpenseService>();
        services.AddScoped<PriceHistoryService>();
        services.AddScoped<SeedService>();
        services.AddScoped<ExportService>();

        return services;
    }
}
