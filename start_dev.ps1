# BizOptimizer Development Mode
# Backend runs separately for development

Write-Host "BizOptimizer Development Mode" -ForegroundColor Cyan
Write-Host "============================" -ForegroundColor Cyan

# Check MySQL service
Write-Host "Checking MySQL service..." -ForegroundColor Yellow
$mysqlService = Get-Service -Name "MySQL80" -ErrorAction SilentlyContinue
if ($mysqlService -and $mysqlService.Status -eq "Running") {
    Write-Host "MySQL80 service is running" -ForegroundColor Green
} else {
    Write-Host "Starting MySQL80 service..." -ForegroundColor Yellow
    try {
        Start-Service -Name "MySQL80"
        Write-Host "MySQL80 service started" -ForegroundColor Green
    } catch {
        Write-Host "Failed to start MySQL service" -ForegroundColor Red
        exit 1
    }
}

# Test MySQL connection
Write-Host "Testing MySQL connection..." -ForegroundColor Yellow
try {
    python -c "import pymysql; conn = pymysql.connect(host='localhost', port=3307, user='bizopt_user', password='bizopt123', database='biznes_optimizer'); conn.close()" 2>$null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "MySQL connection successful" -ForegroundColor Green
    } else {
        Write-Host "MySQL connection failed" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "MySQL connection test error" -ForegroundColor Red
    exit 1
}

# Create default user if needed
Write-Host "Setting up default user..." -ForegroundColor Yellow
try {
    python scripts/seed_data.py 2>$null
    Write-Host "Default user ready (admin@bizopt.local)" -ForegroundColor Green
} catch {
    Write-Host "User setup failed (continuing anyway)" -ForegroundColor Yellow
}

# Set environment variables
$env:DATABASE_HOSTNAME = "localhost"
$env:DATABASE_PORT = "3307"
$env:DATABASE_NAME = "biznes_optimizer"
$env:DATABASE_USERNAME = "bizopt_user"
$env:DATABASE_PASSWORD = "bizopt123"
$env:MYSQL_ROOT_PASSWORD = "Zofusu.22.dwjji0wf9282jjf98f982"
$env:SECRET_KEY = "09d25e094faa6ca2556c818166b7a9563b93f7099f6f0f4caa6cf63b88e8d3e7"
$env:ALGORITHM = "HS256"
$env:ACCESS_TOKEN_EXPIRE_MINUTES = "30"
$env:DISABLE_AI = "1"
$env:BIZOPT_BACKEND_URL = "http://127.0.0.1:8000"
$env:BIZOPT_BACKEND_EMAIL = "admin@bizopt.local"
$env:BIZOPT_BACKEND_PASSWORD = "admin123"

Write-Host "Environment configured" -ForegroundColor Green

# Start backend in separate window
Write-Host "Starting backend server..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "python start_backend.py"
Write-Host "Backend server started in separate window" -ForegroundColor Green

# Wait a moment for backend to start
Start-Sleep -Seconds 3

# Check if backend is running
try {
    $response = Invoke-RestMethod -Uri "http://127.0.0.1:8000/health" -Method Get -TimeoutSec 5
    if ($response.status -eq "ok") {
        Write-Host "Backend API is ready" -ForegroundColor Green
    }
} catch {
    Write-Host "Backend API not ready yet (will start automatically)" -ForegroundColor Yellow
}

# Launch desktop application
Write-Host ""
Write-Host "Launching Desktop Application..." -ForegroundColor Green
Write-Host "Available interfaces:" -ForegroundColor Cyan
Write-Host "  Desktop Application (WPF)" -ForegroundColor Gray
Write-Host "  Web API: http://localhost:8000" -ForegroundColor Gray
Write-Host "  API Docs: http://localhost:8000/docs" -ForegroundColor Gray
Write-Host ""

try {
    dotnet run --project "src\App\BizOptimizer.App.csproj" --configuration Release --verbosity quiet
    Write-Host "Application completed" -ForegroundColor Green
} catch {
    Write-Host "Application failed" -ForegroundColor Red
    exit 1
}