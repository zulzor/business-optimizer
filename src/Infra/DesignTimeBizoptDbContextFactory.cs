using BizOptimizer.Domain.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BizOptimizer.Infra;

public class DesignTimeBizoptDbContextFactory : IDesignTimeDbContextFactory<BizoptDbContext>
{
    public BizoptDbContext CreateDbContext(string[] args)
    {
        var databaseUrl = args?.FirstOrDefault() ?? Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            throw new InvalidOperationException("DATABASE_URL is not configured for design-time DbContext creation.");
        }

        var connectionString = DatabaseUrlUtility.BuildMySqlConnectionString(databaseUrl);
        var optionsBuilder = new DbContextOptionsBuilder<BizoptDbContext>();
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));

        return new BizoptDbContext(optionsBuilder.Options);
    }
}
