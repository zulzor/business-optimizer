using System.Threading;
using System.Threading.Tasks;
using BizOptimizer.App.Configuration;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace BizOptimizer.App.Services;

public sealed class DatabaseSetupService
{
    private readonly AppConfig _config;
    private readonly ILogger<DatabaseSetupService> _logger;
    private string? _lastError;

    public string? LastError => _lastError;

    public DatabaseSetupService(AppConfig config, ILogger<DatabaseSetupService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<bool> EnsureDatabaseSetupAsync(CancellationToken cancellationToken = default)
    {
        _lastError = null;

        try
        {
            _logger.LogInformation("Checking database connectivity...");
            await using var connection = new MySqlConnection(_config.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            _logger.LogInformation("MySQL database is reachable");
            return true;
        }
        catch (Exception ex)
        {
            _lastError = ex.Message;
            _logger.LogError(ex, "Database connectivity check failed");
            return false;
        }
    }
}
