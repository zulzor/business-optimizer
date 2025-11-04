# BizOptimizer unified startup (MySQL + FastAPI + Desktop)
$ErrorActionPreference = "Stop"

Write-Host "=== BizOptimizer Startup ===" -ForegroundColor Cyan

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

# Load environment variables from .env if present
$envFile = Join-Path $root ".env"
if (Test-Path $envFile) {
    Write-Host "Loading environment from .env" -ForegroundColor Yellow
    Get-Content $envFile | ForEach-Object {
        if ($_ -and $_ -notmatch '^\s*#') {
            $name, $value = $_.Split('=', 2)
            if ($name) {
                [Environment]::SetEnvironmentVariable($name.Trim(), $value.Trim())
            }
        }
    }
}

if ([string]::IsNullOrWhiteSpace($env:DATABASE_URL)) {
    Write-Host "DATABASE_URL is not configured. Please set it in .env or environment variables." -ForegroundColor Red
    exit 1
}

if ([string]::IsNullOrWhiteSpace($env:BIZOPT_BACKEND_URL)) {
    $env:BIZOPT_BACKEND_URL = "http://127.0.0.1:8000"
}

# Ensure MySQL service is running
Write-Host "Checking MySQL service..." -ForegroundColor Yellow
$mysqlService = Get-Service -Name "MySQL80" -ErrorAction SilentlyContinue
if ($mysqlService) {
    if ($mysqlService.Status -ne 'Running') {
        Write-Host "Starting MySQL80 service..." -ForegroundColor Yellow
        Start-Service -Name "MySQL80"
        $mysqlService.WaitForStatus('Running', '00:00:20')
    }
    Write-Host "MySQL80 service running" -ForegroundColor Green
} else {
    Write-Host "MySQL service not found (expected MySQL80). Please ensure MySQL 8.0 is installed." -ForegroundColor Red
    exit 1
}

# Helper: simple HTTP ping
function Test-BackendReady {
    param([string]$Url)
    try {
        $response = Invoke-WebRequest -Uri $Url -Method Get -UseBasicParsing -TimeoutSec 2
        return $response.StatusCode -eq 200
    } catch {
        return $false
    }
}

# Start FastAPI backend
$python = Join-Path $root ".venv\Scripts\python.exe"
if (-not (Test-Path $python)) {
    Write-Host ".venv not found. Please create the virtual environment and install dependencies." -ForegroundColor Red
    exit 1
}

$backendArgs = "-m uvicorn src.main:app --host 127.0.0.1 --port 8000"
Write-Host "Starting FastAPI backend..." -ForegroundColor Yellow
$backendProcess = Start-Process $python $backendArgs -WorkingDirectory $root -PassThru -WindowStyle Hidden

try {
    # Wait for backend health
    for ($i = 0; $i -lt 20; $i++) {
        if (Test-BackendReady "$env:BIZOPT_BACKEND_URL/health") {
            Write-Host "Backend API is ready at $($env:BIZOPT_BACKEND_URL)" -ForegroundColor Green
            break
        }
        Start-Sleep -Seconds 1
        if ($backendProcess.HasExited) {
            throw "Backend process exited with code $($backendProcess.ExitCode)"
        }
        if ($i -eq 19) {
            throw "Backend did not respond at $($env:BIZOPT_BACKEND_URL)/health"
        }
    }

    Write-Host "Launching desktop application..." -ForegroundColor Cyan
    dotnet run --project "src\App\BizOptimizer.App.csproj" --configuration Release
}
catch {
    Write-Host "Startup failed: $_" -ForegroundColor Red
    throw
}
finally {
    if ($backendProcess -and -not $backendProcess.HasExited) {
        Write-Host "Stopping FastAPI backend..." -ForegroundColor Yellow
        try {
            $backendProcess.CloseMainWindow() | Out-Null
            Start-Sleep -Seconds 2
            if (-not $backendProcess.HasExited) {
                $backendProcess.Kill()
            }
        } catch {
            # ignore
        }
    }
}

Write-Host "BizOptimizer session finished." -ForegroundColor Green
