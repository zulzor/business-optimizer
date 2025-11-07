using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using BizOptimizer.App.Configuration;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.App.ViewModels;
using BizOptimizer.App.Views;
using BizOptimizer.App.Views.Pages;
using BizOptimizer.Infra;
using BizOptimizer.Infra.Extensions;
using BizOptimizer.Infra.Seed;
using BizOptimizer.Infra.Services;
using BizOptimizer.Interop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.App;

public partial class App : Application
{
    private static string LogPath => Path.Combine(AppContext.BaseDirectory, "app_startup.log");

    private IHost? _host;
    private MySqlServiceHost? _mySqlServiceHost;
    private DatabaseSetupService? _databaseSetupService;
    private BackendProcessHost? _backendProcessHost;
    private ILogger<App>? _logger;
    private SplashWindow? _splashWindow;
    private Task? _backendStartupTask;

    public App()
    {
        var culture = new CultureInfo("ru-RU");
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        DispatcherUnhandledException += (_, e) =>
        {
            try
            {
                File.AppendAllText(LogPath,
                    $"[DispatcherUnhandledException] {DateTime.Now:u} {e.Exception}{Environment.NewLine}");
            }
            catch
            {
                // ignore logging errors
            }

            MessageBox.Show(
                string.Format(Strings.AppUnexpectedErrorMessageFormat, e.Exception),
                Strings.AppCriticalErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            try
            {
                File.AppendAllText(LogPath,
                    $"[UnhandledException] {DateTime.Now:u} {e.ExceptionObject}{Environment.NewLine}");
            }
            catch
            {
                // ignore logging errors
            }
        };
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _splashWindow = new SplashWindow();
        _splashWindow.Show();

        _splashWindow.UpdateStatus(Strings.AppStartupStatusServices);
        _splashWindow.UpdateProgress(10);

        _host = CreateHostBuilder();
        await _host.StartAsync();

        _logger = _host.Services.GetService<ILogger<App>>();
        _mySqlServiceHost = _host.Services.GetRequiredService<MySqlServiceHost>();
        _databaseSetupService = _host.Services.GetRequiredService<DatabaseSetupService>();
        _backendProcessHost = _host.Services.GetRequiredService<BackendProcessHost>();

        _splashWindow.UpdateStatus(Strings.AppStartupStatusMySql);
        _splashWindow.UpdateProgress(30);

        var mySqlReady = await EnsureMySqlAsync();
        var schemaReady = mySqlReady && await EnsureDatabaseSchemaAsync();

        if (!mySqlReady || !schemaReady)
        {
            var message = !mySqlReady
                ? string.Format(Strings.AppStartupMySqlFailedFormat, _mySqlServiceHost?.LastError ?? Strings.AppDetailsMissing)
                : string.Format(Strings.AppStartupMigrationsFailedFormat, _databaseSetupService?.LastError ?? Strings.AppDetailsMissing);

            _logger?.LogError("Database initialization failed: {Message}", message);

            MessageBox.Show(
                string.Format(Strings.AppStartupCannotContinueMessageFormat, message),
                Strings.AppStartupDbErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
            return;
        }

        _splashWindow.UpdateStatus(Strings.AppStartupStatusBackend);
        _splashWindow.UpdateProgress(60);

        var mainVm = _host.Services.GetRequiredService<MainWindowViewModel>();
        mainVm.IsBackendOnline = false;
        mainVm.BackendStatusText = Strings.AppStartupBackendStarting;

        _backendStartupTask = Task.Run(async () =>
        {
            var backendReady = await EnsureBackendAsync();
            await Dispatcher.InvokeAsync(() =>
            {
                mainVm.UpdateBackendStatus(backendReady, _backendProcessHost?.LastError);
                if (!backendReady && _backendProcessHost?.LastError is { } details)
                {
                    _logger?.LogWarning("Backend API did not start automatically: {Details}", details);
                }
            });
        });

        _splashWindow.UpdateStatus(Strings.AppStartupStatusSeed);
        _splashWindow.UpdateProgress(75);

        var seedResult = await InitializeDatabaseAsync(_host.Services);

        _splashWindow.UpdateStatus(Strings.AppStartupStatusSync);
        _splashWindow.UpdateProgress(85);

        if (_backendStartupTask is not null)
        {
            try
            {
                await _backendStartupTask;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Backend startup task failed.");
            }
        }

        await RunInitialSyncAsync(_host.Services);

        _splashWindow.UpdateStatus(Strings.AppStartupStatusMainWindow);
        _splashWindow.UpdateProgress(95);

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;

        await Task.Delay(500);

        _splashWindow.CompleteLoading();
        MainWindow.Show();

        if (!seedResult.Success)
        {
            var message = seedResult.MissingFiles.Count > 0
                ? string.Format(Strings.AppSeedMissingFormat, string.Join(Environment.NewLine, seedResult.MissingFiles))
                : string.Format(Strings.AppSeedErrorsFormat, string.Join(Environment.NewLine, seedResult.Errors));

            MessageBox.Show(MainWindow, message, Strings.AppSeedDialogTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        _splashWindow?.Close();

        if (_backendProcessHost is not null)
        {
            await _backendProcessHost.DisposeAsync();
        }

        if (_mySqlServiceHost is not null)
        {
            await _mySqlServiceHost.DisposeAsync();
        }

        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private async Task RunInitialSyncAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();
        var logger = scope.ServiceProvider.GetService<ILogger<App>>();

        try
        {
            var productResult = await syncService.SyncProductsAsync();
            if (productResult.Success)
            {
                logger?.LogInformation("Initial product sync completed: {Message}", productResult.Message);
            }
            else
            {
                logger?.LogWarning("Initial product sync issue: {Message}", productResult.Message);
            }

            var expenseResult = await syncService.SyncExpensesAsync();
            if (expenseResult.Success)
            {
                logger?.LogInformation("Initial expense sync completed: {Message}", expenseResult.Message);
            }
            else
            {
                logger?.LogWarning("Initial expense sync issue: {Message}", expenseResult.Message);
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Initial synchronization failed.");
        }
    }

    private static IHost CreateHostBuilder()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.AddDebug();
        builder.Logging.AddConsole();

        var appDirectory = AppContext.BaseDirectory;
        var dataDirectory = Path.Combine(appDirectory, "data");
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");

        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            throw new InvalidOperationException(Strings.AppDatabaseUrlMissing);
        }

        var backendUrl = Environment.GetEnvironmentVariable("BIZOPT_BACKEND_URL") ?? "http://127.0.0.1:8000";
        var backendEmail = Environment.GetEnvironmentVariable("BIZOPT_BACKEND_EMAIL") ?? "admin@bizopt.local";
        var backendPassword = Environment.GetEnvironmentVariable("BIZOPT_BACKEND_PASSWORD") ?? "admin123";

        var appConfig = new AppConfig(databaseUrl, dataDirectory)
        {
            BackendBaseAddress = backendUrl,
            BackendUserEmail = backendEmail,
            BackendUserPassword = backendPassword,
        };

        builder.Services.AddSingleton(appConfig);
        builder.Services.AddHttpClient<IBackendClient, BackendClient>((services, client) =>
        {
            var cfg = services.GetRequiredService<AppConfig>();
            client.BaseAddress = new Uri(cfg.BackendBaseAddress);
        });

        builder.Services.AddBizOptimizerInfra(appConfig.DatabaseUrl);

        builder.Services.AddSingleton<DialogService>();
        builder.Services.AddSingleton<ToastService>();
        builder.Services.AddSingleton<AppStatusService>();
        builder.Services.AddSingleton<UserPreferencesService>();
        builder.Services.AddSingleton<MySqlServiceHost>();
        builder.Services.AddSingleton<DatabaseSetupService>();
        builder.Services.AddSingleton<BackendProcessHost>();
        builder.Services.AddScoped<ISyncService, SyncService>();

        builder.Services.AddSingleton<MainWindowViewModel>();
        builder.Services.AddSingleton<ExpensesViewModel>();
        builder.Services.AddSingleton<ProductsViewModel>();
        builder.Services.AddSingleton<AnalyticsViewModel>();
        builder.Services.AddSingleton<PriceHistoryViewModel>();
        builder.Services.AddSingleton<SettingsViewModel>();

        builder.Services.AddTransient<ExpensesPage>();
        builder.Services.AddTransient<ProductsPage>();
        builder.Services.AddTransient<PriceHistoryPage>();
        builder.Services.AddTransient<AnalyticsPage>();
        builder.Services.AddTransient<SettingsPage>();

        builder.Services.AddSingleton<MainWindow>();

        return builder.Build();
    }

    private async Task<bool> EnsureMySqlAsync()
    {
        if (_mySqlServiceHost is null)
        {
            return false;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var started = await _mySqlServiceHost.EnsureStartedAsync(cts.Token);
            if (!started)
            {
                _logger?.LogWarning("MySQL startup returned false");
            }

            return started;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "MySQL startup failed");
            return false;
        }
    }

    private async Task<bool> EnsureDatabaseSchemaAsync()
    {
        if (_databaseSetupService is null)
        {
            return false;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            return await _databaseSetupService.EnsureDatabaseSetupAsync(cts.Token);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Database setup failed");
            return false;
        }
    }

    private async Task<bool> EnsureBackendAsync()
    {
        if (_backendProcessHost is null)
        {
            return false;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            return await _backendProcessHost.EnsureStartedAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            _logger?.LogInformation("Backend startup timeout - continuing offline");
            return false;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Backend startup failed");
            return false;
        }
    }

    private static async Task<SeedResult> InitializeDatabaseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BizoptDbContext>();
        await dbContext.Database.MigrateAsync();

        var config = scope.ServiceProvider.GetRequiredService<AppConfig>();
        var seedService = scope.ServiceProvider.GetRequiredService<SeedService>();

        var dataDir = config.DataDirectory;
        if (!Directory.Exists(dataDir))
        {
            var dir = AppContext.BaseDirectory;
            for (var i = 0; i < 6; i++)
            {
                var candidate = Path.GetFullPath(Path.Combine(dir, "data"));
                if (Directory.Exists(candidate))
                {
                    dataDir = candidate;
                    break;
                }

                dir = Path.GetFullPath(Path.Combine(dir, ".."));
            }
        }

        return await seedService.EnsureSeedDataAsync(dataDir);
    }
}

