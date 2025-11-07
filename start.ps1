# BizOptimizer unified startup (MySQL + FastAPI + Desktop + Web)
$ErrorActionPreference = "Stop"

Write-Host "=== BizOptimizer Startup ===" -ForegroundColor Cyan

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root
New-Item -ItemType Directory -Path (Join-Path $root "logs") -ErrorAction SilentlyContinue | Out-Null

# Load environment variables from .env if present
$envFile = Join-Path $root ".env"
if (Test-Path $envFile) {
    Write-Host "Loading environment from .env" -ForegroundColor Yellow
    Get-Content $envFile | ForEach-Object {
        if ($_ -and $_ -notmatch '^\s*#') {
            $parts = $_.Split('=', 2)
            if ($parts.Count -gt 0) {
                $name = $parts[0].Trim()
                $value = if ($parts.Count -gt 1) { $parts[1].Trim() } else { "" }
                if ($name) {
                    [Environment]::SetEnvironmentVariable($name, $value)
                }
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

$apiUrl = if ([string]::IsNullOrWhiteSpace($env:NEXT_PUBLIC_API_URL)) { "<not set>" } else { $env:NEXT_PUBLIC_API_URL }
$devEmail = if ([string]::IsNullOrWhiteSpace($env:NEXT_PUBLIC_DEV_EMAIL)) { "<not set>" } else { $env:NEXT_PUBLIC_DEV_EMAIL }
Write-Host ("Using NEXT_PUBLIC_API_URL={0}" -f $apiUrl) -ForegroundColor Yellow
Write-Host ("Using NEXT_PUBLIC_DEV_EMAIL={0}" -f $devEmail) -ForegroundColor Yellow

Write-Host "Checking MySQL service..." -ForegroundColor Yellow
$mysqlService = Get-Service -Name "MySQL80" -ErrorAction SilentlyContinue
if ($null -ne $mysqlService) {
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

function Ensure-PortFree {
    param(
        [Parameter(Mandatory = $true)]
        [int]$Port,
        [string]$ServiceName = "service"
    )

    try {
        $connections = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
    } catch {
        return
    }

    if ($connections) {
        $pids = $connections | Select-Object -ExpandProperty OwningProcess -Unique
        foreach ($pidValue in $pids) {
            try {
                $proc = Get-Process -Id $pidValue -ErrorAction Stop
                Write-Host "$ServiceName port $Port already in use by $($proc.ProcessName) (PID $pidValue). Stopping process..." -ForegroundColor Yellow
                Stop-Process -Id $pidValue -Force -ErrorAction Stop
            } catch {
                Write-Host ("Failed to stop PID {0} on port {1}: {2}" -f $pidValue, $Port, $_) -ForegroundColor Red
                throw
            }
        }
        Start-Sleep -Milliseconds 500
    }
}

function Test-BackendReady {
    param([string]$Url)
    try {
        $response = Invoke-WebRequest -Uri $Url -Method Get -UseBasicParsing -TimeoutSec 2
        return $response.StatusCode -eq 200
    } catch {
        return $false
    }
}

$python = Join-Path $root ".venv\Scripts\python.exe"
if (-not (Test-Path $python)) {
    Write-Host ".venv not found. Please create the virtual environment and install dependencies." -ForegroundColor Red
    exit 1
}

Ensure-PortFree -Port 8000 -ServiceName "Backend"
# use a dedicated uvicorn worker config to avoid blocking the main shell
$backendArgs = "-m uvicorn src.main:app --host 127.0.0.1 --port 8000"

Write-Host "Applying seed data..." -ForegroundColor Yellow
$seedLog = Join-Path $root "logs\seed.log"
try {
    & $python "scripts\seed_data.py" *> $seedLog
} catch {
    Write-Host "Seed script threw an exception. See $seedLog for details." -ForegroundColor Red
    throw
}
if ($LASTEXITCODE -ne 0) {
    Write-Host "Seed script failed with exit code $LASTEXITCODE. Check logs/seed.log for details." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host "Starting FastAPI backend..." -ForegroundColor Yellow
$backendLog = Join-Path $root "logs\backend.log"
$backendErr = Join-Path $root "logs\backend.err.log"
if (Test-Path $backendLog) { Remove-Item $backendLog -ErrorAction SilentlyContinue }
if (Test-Path $backendErr) { Remove-Item $backendErr -ErrorAction SilentlyContinue }
$backendProcess = Start-Process -FilePath $python -ArgumentList $backendArgs -WorkingDirectory $root -PassThru -WindowStyle Hidden -RedirectStandardOutput $backendLog -RedirectStandardError $backendErr

$webPath = Join-Path $root "web"
$frontendProcess = $null
if (Test-Path $webPath) {
    Write-Host "Starting Next.js dev server..." -ForegroundColor Yellow
    $npmCmd = Get-Command "npm.cmd" -ErrorAction SilentlyContinue
    if ($npmCmd) {
        $npmCommand = $npmCmd.Source
    } else {
        $npm = Get-Command "npm" -ErrorAction SilentlyContinue
        if ($npm) {
            $npmCommand = $npm.Source
        }
    }
    if (-not $npmCommand) {
        Write-Host "npm command not found. Install Node.js and ensure npm is in PATH." -ForegroundColor Red
    }
    else {
        Ensure-PortFree -Port 3000 -ServiceName "Next.js dev server"
        $frontendProcess = Start-Process -FilePath $npmCommand -ArgumentList @("run","dev","--","--port","3000") -WorkingDirectory $webPath -PassThru
    }
}

try {
    $healthEndpoint = "{0}/health" -f ($env:BIZOPT_BACKEND_URL.TrimEnd('/'))
    for ($i = 0; $i -lt 20; $i++) {
        if ($backendProcess.HasExited) {
            $errorDetails = ""
            if (Test-Path $backendErr) {
                $errorDetails = Get-Content $backendErr -Raw
            }
            throw "Backend process exited with code $($backendProcess.ExitCode). Logs: $errorDetails"
        }
        if (Test-BackendReady $healthEndpoint) {
            Write-Host "Backend API is ready at $healthEndpoint" -ForegroundColor Green
            break
        }
        Start-Sleep -Seconds 1
        if ($i -eq 19) {
            throw "Backend did not respond at $healthEndpoint"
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
            Stop-Process -Id $backendProcess.Id -Force
        } catch { }
    }

    if ($frontendProcess -and -not $frontendProcess.HasExited) {
        Write-Host "Stopping Next.js dev server..." -ForegroundColor Yellow
        try {
            Stop-Process -Id $frontendProcess.Id -Force
        } catch { }
    }
}

Write-Host "BizOptimizer session finished." -ForegroundColor Green
