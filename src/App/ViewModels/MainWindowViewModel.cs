using System;
using System.Collections.ObjectModel;
using System.Windows;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizOptimizer.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly ToastService _toastService;
    private readonly AppStatusService _statusService;

    public MainWindowViewModel(ToastService toastService, AppStatusService statusService)
    {
        _toastService = toastService;
        _statusService = statusService;
        _statusService.StatusChanged += OnStatusChanged;
        RefreshStatusTexts();
    }

    [ObservableProperty]
    private string _headerTitle = "BizOptimizer Desktop";

    [ObservableProperty]
    private string _headerSubtitle = Strings.HeaderSubtitleDefault;

    [ObservableProperty]
    private string _backendStatusText = Strings.MainWindowBackendChecking;

    [ObservableProperty]
    private bool _isBackendOnline;

    [ObservableProperty]
    private string _dataStatusText = Strings.MainWindowDataNotLoaded;

    [ObservableProperty]
    private string _syncStatusText = Strings.MainWindowSyncNotRun;

    public ReadOnlyObservableCollection<ToastMessage> Toasts => _toastService.Toasts;

    public void UpdateHeader(string title, string subtitle)
    {
        HeaderTitle = title;
        HeaderSubtitle = subtitle;
    }

    public void UpdateBackendStatus(bool online, string? message = null)
    {
        IsBackendOnline = online;
        BackendStatusText = online
            ? Strings.MainWindowBackendOnline
            : string.IsNullOrWhiteSpace(message) ? Strings.MainWindowBackendOffline : message;

        if (online)
        {
            _toastService.ShowSuccess(Strings.MainWindowBackendOnline);
        }
        else
        {
            _toastService.ShowWarning(Strings.MainWindowBackendOffline, message);
        }
    }

    private void OnStatusChanged()
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.Invoke(RefreshStatusTexts);
        }
        else
        {
            RefreshStatusTexts();
        }
    }

    private void RefreshStatusTexts()
    {
        if (_statusService.LastDataRefreshUtc is DateTime dataUtc)
        {
            var local = dataUtc.ToLocalTime();
            var source = string.IsNullOrWhiteSpace(_statusService.LastDataRefreshSource)
                ? string.Empty
                : $" ({_statusService.LastDataRefreshSource})";
            DataStatusText = string.Format(Strings.MainWindowDataUpdatedFormat, local, source);
        }
        else
        {
            DataStatusText = Strings.MainWindowDataNotLoaded;
        }

        if (_statusService.LastSyncUtc is DateTime syncUtc)
        {
            SyncStatusText = string.Format(Strings.MainWindowSyncUpdatedFormat, syncUtc.ToLocalTime());
        }
        else
        {
            SyncStatusText = Strings.MainWindowSyncNotRun;
        }
    }
}
