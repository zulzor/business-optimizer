using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BizOptimizer.App.Configuration;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.App.Services;

public sealed class BackendProcessHost : IAsyncDisposable
{
    private readonly AppConfig _config;
    private readonly ILogger<BackendProcessHost> _logger;
    private Process? _process;
    private bool _startedByApp;
    private volatile bool _backendReportedReady;
    private string? _lastError;

    public string? LastError => _lastError;

    public BackendProcessHost(AppConfig config, ILogger<BackendProcessHost> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<bool> EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        _lastError = null;

        if (await IsBackendReachableAsync(cancellationToken))
        {
            _logger.LogInformation("Backend already running at {Address}", _config.BackendBaseAddress);
            return true;
        }

        var repositoryRoot = FindRepositoryRoot();
        if (repositoryRoot is null)
        {
            _logger.LogWarning("Unable to locate repository root. Start the backend manually.");
            _lastError = "Repository root was not found.";
            return false;
        }

        var venvSetupResult = await EnsureVirtualEnvironmentAsync(repositoryRoot, cancellationToken);
        if (!venvSetupResult.Success)
        {
            _lastError = venvSetupResult.Error;
            return false;
        }

        var pythonExecutable = venvSetupResult.PythonPath ?? ResolvePythonExecutable();
        if (pythonExecutable is null)
        {
            _logger.LogWarning(
                "Python executable not found. Set the BIZOPTIMIZER_PYTHON environment variable or ensure python is in PATH.");
            _lastError = "Python executable not found (configure BIZOPTIMIZER_PYTHON).";
            return false;
        }

        var venvPython = Path.Combine(repositoryRoot, ".venv", "Scripts", "python.exe");
        if (File.Exists(venvPython))
        {
            pythonExecutable = venvPython;
            _logger.LogInformation("Using virtual environment Python: {Python}", pythonExecutable);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = pythonExecutable,
            Arguments = "start_backend.py",
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        startInfo.EnvironmentVariables["DATABASE_HOSTNAME"] = "localhost";
        startInfo.EnvironmentVariables["DATABASE_PORT"] = "3307";
        startInfo.EnvironmentVariables["DATABASE_NAME"] = "biznes_optimizer";
        startInfo.EnvironmentVariables["DATABASE_USERNAME"] = "bizopt_user";
        startInfo.EnvironmentVariables["DATABASE_PASSWORD"] = "bizopt123";
        startInfo.EnvironmentVariables["MYSQL_ROOT_PASSWORD"] = "Zofusu.22.dwjji0wf9282jjf98f982";
        startInfo.EnvironmentVariables["SECRET_KEY"] = "09d25e094faa6ca2556c818166b7a9563b93f7099f6f0f4caa6cf63b88e8d3e7";
        startInfo.EnvironmentVariables["ALGORITHM"] = "HS256";
        startInfo.EnvironmentVariables["ACCESS_TOKEN_EXPIRE_MINUTES"] = "30";
        startInfo.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
        
        foreach (System.Collections.DictionaryEntry env in Environment.GetEnvironmentVariables())
        {
            var key = env.Key.ToString();
            var value = env.Value?.ToString();
            if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value) && !startInfo.EnvironmentVariables.ContainsKey(key))
            {
                startInfo.EnvironmentVariables[key] = value;
            }
        }

        try
        {
            _process = Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start backend process.");
            _lastError = $"Failed to start uvicorn: {ex.Message}";
            return false;
        }

        if (_process is null)
        {
            _logger.LogError("Failed to start backend process: process instance is null.");
            _lastError = "Process.Start returned null.";
            return false;
        }

        _startedByApp = true;
        _backendReportedReady = false;
        _process.EnableRaisingEvents = true;
        _process.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                _logger.LogInformation("[backend] {Line}", args.Data);
                if (args.Data.Contains("Application startup complete", StringComparison.OrdinalIgnoreCase) ||
                    args.Data.Contains("Uvicorn running on", StringComparison.OrdinalIgnoreCase))
                {
                    _backendReportedReady = true;
                }
            }
        };
        _process.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                _logger.LogError("[backend] {Line}", args.Data);
                _lastError = args.Data;
            }
        };
        _process.Exited += (_, _) =>
        {
            if (_process?.ExitCode is { } code)
            {
                _logger.LogError("Backend process exited with code {Code}.", code);
                _lastError ??= $"Backend process exited with code {code}.";
            }
        };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        for (var attempt = 0; attempt < 10; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_process.HasExited)
            {
                _logger.LogInformation("Backend process exited with code {Code} - continuing in offline mode.", _process.ExitCode);
                return false;
            }

            if (_backendReportedReady)
            {
                _logger.LogInformation("Backend reported ready via stdout.");
                return true;
            }

            if (await IsBackendReachableAsync(cancellationToken))
            {
                _logger.LogInformation("Backend started and is reachable at {Address}.", _config.BackendBaseAddress);
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200), cancellationToken);
        }

        _logger.LogInformation("Backend not available - app running in offline mode.");
        return false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is null)
        {
            return;
        }

        try
        {
            if (_startedByApp && !_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to stop backend process.");
        }
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    private async Task<bool> IsBackendReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(_config.BackendBaseAddress) };
            using var response = await client.GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Health check attempt failed.");
            _lastError ??= $"Health check failed: {ex.Message}";
            return false;
        }
    }

    private static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        for (var depth = 0; depth < 8 && directory is not null; depth++)
        {
            var requirements = Path.Combine(directory.FullName, "requirements.txt");
            var srcFolder = Path.Combine(directory.FullName, "src");

            if (File.Exists(requirements) && Directory.Exists(srcFolder))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private record VenvSetupResult(bool Success, string? PythonPath, string? Error);

    private async Task<VenvSetupResult> EnsureVirtualEnvironmentAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
        var venvPath = Path.Combine(repositoryRoot, ".venv");
        var venvPython = Path.Combine(venvPath, "Scripts", "python.exe");

        if (File.Exists(venvPython))
        {
            _logger.LogInformation("Virtual environment already exists at {VenvPath}", venvPath);
            
            if (await CheckDependenciesAsync(venvPython, repositoryRoot, cancellationToken))
            {
                return new VenvSetupResult(true, venvPython, null);
            }
            
            _logger.LogInformation("Installing Python dependencies...");
            if (await InstallDependenciesAsync(venvPython, repositoryRoot, cancellationToken))
            {
                return new VenvSetupResult(true, venvPython, null);
            }
            
            return new VenvSetupResult(false, null, "Failed to install Python dependencies");
        }

        _logger.LogInformation("Creating virtual environment at {VenvPath}", venvPath);
        
        var systemPython = ResolvePythonExecutable();
        if (systemPython is null)
        {
            return new VenvSetupResult(false, null, "System Python not found");
        }

        var createVenvInfo = new ProcessStartInfo
        {
            FileName = systemPython,
            Arguments = $"-m venv \"{venvPath}\"",
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        try
        {
            using var createProcess = Process.Start(createVenvInfo);
            if (createProcess is null)
            {
                return new VenvSetupResult(false, null, "Failed to start venv creation process");
            }

            await createProcess.WaitForExitAsync(cancellationToken);
            
            if (createProcess.ExitCode != 0)
            {
                var error = await createProcess.StandardError.ReadToEndAsync();
                return new VenvSetupResult(false, null, $"Failed to create virtual environment: {error}");
            }

            if (File.Exists(venvPython) && await InstallDependenciesAsync(venvPython, repositoryRoot, cancellationToken))
            {
                return new VenvSetupResult(true, venvPython, null);
            }

            return new VenvSetupResult(false, null, "Failed to install dependencies in new virtual environment");
        }
        catch (Exception ex)
        {
            return new VenvSetupResult(false, null, $"Exception during venv setup: {ex.Message}");
        }
    }

    private async Task<bool> CheckDependenciesAsync(string pythonPath, string repositoryRoot, CancellationToken cancellationToken)
    {
        try
        {
            var checkInfo = new ProcessStartInfo
            {
                FileName = pythonPath,
                Arguments = "-c \"import fastapi, uvicorn, sqlalchemy, pymysql; print('Dependencies OK')\"",
                WorkingDirectory = repositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(checkInfo);
            if (process is null) return false;

            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            var processTask = process.WaitForExitAsync(cancellationToken);
            
            var completedTask = await Task.WhenAny(processTask, timeoutTask);
            
            if (completedTask == timeoutTask)
            {
                try { process.Kill(); } catch { }
                return false;
            }

            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private async Task<bool> InstallDependenciesAsync(string pythonPath, string repositoryRoot, CancellationToken cancellationToken)
    {
        try
        {
            var requirementsPath = Path.Combine(repositoryRoot, "requirements.txt");
            if (!File.Exists(requirementsPath))
            {
                _logger.LogWarning("requirements.txt not found at {Path}", requirementsPath);
                return false;
            }

            var criticalPackages = "fastapi uvicorn sqlalchemy pydantic-settings python-multipart pymysql alembic";
            
            var installInfo = new ProcessStartInfo
            {
                FileName = pythonPath,
                Arguments = $"-m pip install {criticalPackages}",
                WorkingDirectory = repositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(installInfo);
            if (process is null) return false;

            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(60), cancellationToken);
            var processTask = process.WaitForExitAsync(cancellationToken);
            
            var completedTask = await Task.WhenAny(processTask, timeoutTask);
            
            if (completedTask == timeoutTask)
            {
                _logger.LogWarning("Critical dependency installation timed out");
                try { process.Kill(); } catch { }
                return false;
            }

            if (process.ExitCode == 0)
            {
                _logger.LogInformation("Critical Python dependencies installed successfully");
                return true;
            }
            else
            {
                var error = await process.StandardError.ReadToEndAsync();
                _logger.LogError("Failed to install critical dependencies: {Error}", error);
                
                return await InstallPackagesIndividually(pythonPath, repositoryRoot, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during dependency installation");
            return false;
        }
    }

    private async Task<bool> InstallPackagesIndividually(string pythonPath, string repositoryRoot, CancellationToken cancellationToken)
    {
        var packages = new[] { "fastapi", "uvicorn", "sqlalchemy", "pydantic-settings", "python-multipart", "pymysql", "alembic" };
        var successCount = 0;

        foreach (var package in packages)
        {
            try
            {
                var installInfo = new ProcessStartInfo
                {
                    FileName = pythonPath,
                    Arguments = $"-m pip install {package}",
                    WorkingDirectory = repositoryRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };

                using var process = Process.Start(installInfo);
                if (process != null)
                {
                    await process.WaitForExitAsync(cancellationToken);
                    if (process.ExitCode == 0)
                    {
                        successCount++;
                        _logger.LogInformation("Successfully installed {Package}", package);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to install {Package}", package);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error installing {Package}", package);
            }
        }

        return successCount >= 5;
    }

    private static string? ResolvePythonExecutable()
    {
        var preferred = Environment.GetEnvironmentVariable("BIZOPTIMIZER_PYTHON");
        if (!string.IsNullOrWhiteSpace(preferred) && File.Exists(preferred))
        {
            return preferred;
        }

        var candidates = new[] { "python", "python3", "py" };

        foreach (var candidate in candidates)
        {
            try
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = candidate,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };

                using var process = Process.Start(processInfo);
                if (process is null)
                {
                    continue;
                }

                process.WaitForExit(3000);
                if (process.ExitCode == 0)
                {
                    return candidate;
                }
            }
            catch
            {
                // ignore and try next candidate
            }
        }

        return null;
    }
}

