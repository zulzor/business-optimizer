using System;

namespace BizOptimizer.App.Services;

public sealed class AppStatusService
{
    public event Action? StatusChanged;

    public DateTime? LastDataRefreshUtc { get; private set; }

    public string? LastDataRefreshSource { get; private set; }

    public DateTime? LastSyncUtc { get; private set; }

    public void RecordDataRefresh(DateTime timestampUtc, string source)
    {
        LastDataRefreshUtc = timestampUtc;
        LastDataRefreshSource = source;
        StatusChanged?.Invoke();
    }

    public void RecordSync(DateTime timestampUtc)
    {
        LastSyncUtc = timestampUtc;
        StatusChanged?.Invoke();
    }
}
