using BizOptimizer.Domain.Utilities;

namespace BizOptimizer.App.Configuration;

public sealed record AppConfig(string DatabaseUrl, string DataDirectory)
{
    public string BackendBaseAddress { get; init; } = "http://127.0.0.1:8000";

    public string BackendUserEmail { get; init; } = "admin@bizopt.local";

    public string BackendUserPassword { get; init; } = "admin123";

    public string DatabaseDisplayName => DatabaseUrlUtility.BuildDisplayName(DatabaseUrl);

    public bool IsMySql => DatabaseUrlUtility.IsMySql(DatabaseUrl);

    public string ConnectionString => DatabaseUrlUtility.BuildMySqlConnectionString(DatabaseUrl);
}
