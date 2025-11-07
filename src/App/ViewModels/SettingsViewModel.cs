using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using BizOptimizer.App.Configuration;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.Domain.Utilities;
using BizOptimizer.Infra.Seed;
using BizOptimizer.Infra.Services;
using BizOptimizer.Interop;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Linq;

namespace BizOptimizer.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppConfig _config;
    private readonly SeedService _seedService;
    private readonly DialogService _dialogService;
    private readonly IBackendClient _backendClient;
    private readonly ISyncService _syncService;

    public SettingsViewModel(
        AppConfig config,
        SeedService seedService,
        DialogService dialogService,
        IBackendClient backendClient,
        ISyncService syncService)
    {
        _config = config;
        _seedService = seedService;
        _dialogService = dialogService;
        _backendClient = backendClient;
        _syncService = syncService;

        DataDirectory = config.DataDirectory;
        DatabaseInfo = config.DatabaseDisplayName;
        IsDarkTheme = false;

        RefreshDatabaseWarning();
    }

    [ObservableProperty]
    private string _databaseInfo = string.Empty;

    [ObservableProperty]
    private string _dataDirectory = string.Empty;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _databaseWarning;

    public bool HasDatabaseWarning => !string.IsNullOrWhiteSpace(DatabaseWarning);

    [RelayCommand]
    private void OpenDataFolder()
    {
        if (!Directory.Exists(DataDirectory))
        {
            Directory.CreateDirectory(DataDirectory);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = DataDirectory,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private async Task BackupDatabaseAsync()
    {
        await _dialogService.ShowInfoAsync(
            Strings.SettingsBackupTitle,
            Strings.SettingsBackupMessage);
    }

    [RelayCommand]
    private async Task ReimportSeedsAsync()
    {
        try
        {
            IsBusy = true;
            Directory.CreateDirectory(DataDirectory);

            var result = await _seedService.EnsureSeedDataAsync(
                DataDirectory,
                force: true,
                preserveExistingValues: true);

            if (!result.Success)
            {
                var message = result.MissingFiles.Count > 0
                    ? string.Format(Strings.SettingsReimportMissingFormat, string.Join(Environment.NewLine, result.MissingFiles))
                    : string.Format(Strings.SettingsReimportErrorsFormat, string.Join(Environment.NewLine, result.Errors));

                await _dialogService.ShowErrorAsync(Strings.SettingsReimportTitle, message);
            }
            else
            {
                await _dialogService.ShowInfoAsync(Strings.SettingsReimportTitle, Strings.SettingsReimportSuccessMessage);
            }
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.SettingsReimportTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        // TODO: move theme switching into a dedicated service when theming is implemented.
    }

    [RelayCommand]
    private async Task TestBackendAsync()
    {
        try
        {
            IsBusy = true;
            var isAlive = await _backendClient.PingAsync();
            if (isAlive)
            {
                await _dialogService.ShowInfoAsync(Strings.SettingsTestApiTitle, Strings.SettingsTestApiSuccess);
            }
            else
            {
                await _dialogService.ShowWarningAsync(Strings.SettingsTestApiTitle, Strings.SettingsTestApiWarning);
            }
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.SettingsTestApiTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SyncBackendAsync()
    {
        try
        {
            IsBusy = true;
            var summaries = new List<SyncSummary>();
            summaries.Add(await _syncService.SyncProductsAsync());
            summaries.Add(await _syncService.SyncExpensesAsync());

            var combinedMessage = string.Join(Environment.NewLine, summaries.Select(s => s.Message));
            if (summaries.All(s => s.Success))
            {
                await _dialogService.ShowInfoAsync(Strings.SettingsSyncTitle, combinedMessage);
            }
            else
            {
                await _dialogService.ShowWarningAsync(Strings.SettingsSyncTitle, combinedMessage);
            }
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.SettingsSyncTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RefreshDatabaseWarning()
    {
        try
        {
            DatabaseUrlUtility.BuildMySqlConnectionString(_config.DatabaseUrl);
            DatabaseWarning = string.Empty;
        }
        catch (Exception ex)
        {
            DatabaseWarning = string.Format(Strings.SettingsDatabaseUrlWarningFormat, ex.Message);
        }

        OnPropertyChanged(nameof(HasDatabaseWarning));
    }
}
