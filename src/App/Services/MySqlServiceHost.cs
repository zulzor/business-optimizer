using System.Diagnostics;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;
using BizOptimizer.App.Configuration;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace BizOptimizer.App.Services;

public sealed class MySqlServiceHost : IAsyncDisposable
{
    private readonly AppConfig _config;
    private readonly ILogger<MySqlServiceHost> _logger;
    private readonly string _connectionString;
    private string? _lastError;

    public string? LastError => _lastError;

    public MySqlServiceHost(AppConfig config, ILogger<MySqlServiceHost> logger)
    {
        _config = config;
        _logger = logger;
        _connectionString = config.ConnectionString;
    }

    public async Task<bool> EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        _lastError = null;

        try
        {
            var service = GetMySqlService();
            if (service == null)
            {
                _lastError = "MySQL80 service not found. Please install MySQL 8.0";
                _logger.LogWarning("MySQL80 service not found");
                return false;
            }

            _logger.LogInformation("MySQL80 service status: {Status}", service.Status);

            if (service.Status == ServiceControllerStatus.Stopped)
            {
                _logger.LogInformation("Starting MySQL80 service...");

                try
                {
                    service.Start();
                    service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                    _logger.LogInformation("MySQL80 service started successfully");
                }
                catch (Exception ex)
                {
                    _lastError = $"Failed to start MySQL80 service: {ex.Message}";
                    _logger.LogError(ex, "Failed to start MySQL80 service");
                    return false;
                }
            }

            if (service.Status != ServiceControllerStatus.Running)
            {
                _lastError = $"MySQL80 service is in unexpected state: {service.Status}";
                _logger.LogWarning("MySQL80 service is in unexpected state: {Status}", service.Status);
                return false;
            }

            return await VerifyMySqlConnectionAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _lastError = $"Error checking MySQL service: {ex.Message}";
            _logger.LogError(ex, "Error checking MySQL service");
            return false;
        }
    }

    private async Task<bool> VerifyMySqlConnectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            _logger.LogInformation("MySQL connection verified successfully");
            return true;
        }
        catch (Exception ex)
        {
            _lastError = $"MySQL connection failed: {ex.Message}";
            _logger.LogError(ex, "MySQL connection verification failed");
            return false;
        }
    }

    private static ServiceController? GetMySqlService()
    {
        try
        {
            return ServiceController.GetServices().FirstOrDefault(s =>
                s.ServiceName.Equals("MySQL80", StringComparison.OrdinalIgnoreCase) ||
                s.ServiceName.Equals("MySQL", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return null;
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
