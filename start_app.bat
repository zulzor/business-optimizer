@echo off
chcp 65001 >nul
echo 🚀 BizOptimizer Quick Start
echo ========================
echo.

REM Check if MySQL service is running
echo 🔍 Checking MySQL service...
sc query MySQL80 | find "RUNNING" >nul
if %errorlevel% neq 0 (
    echo ⚠️  Starting MySQL80 service...
    net start MySQL80
    if %errorlevel% neq 0 (
        echo ❌ Failed to start MySQL service
        echo Please start MySQL80 service manually
        pause
        exit /b 1
    )
    echo ✅ MySQL80 service started
) else (
    echo ✅ MySQL80 service is running
)

REM Set environment variables
set DATABASE_HOSTNAME=localhost
set DATABASE_PORT=3307
set DATABASE_NAME=biznes_optimizer
set DATABASE_USERNAME=bizopt_user
set DATABASE_PASSWORD=bizopt123
set MYSQL_ROOT_PASSWORD=Zofusu.22.dwjji0wf9282jjf98f982
set SECRET_KEY=09d25e094faa6ca2556c818166b7a9563b93f7099f6f0f4caa6cf63b88e8d3e7
set ALGORITHM=HS256
set ACCESS_TOKEN_EXPIRE_MINUTES=30
set DISABLE_AI=1
set BIZOPT_BACKEND_URL=http://127.0.0.1:8000
set BIZOPT_BACKEND_EMAIL=admin@bizopt.local
set BIZOPT_BACKEND_PASSWORD=admin123

echo ✅ Environment configured
echo.
echo 🎯 Launching BizOptimizer Desktop...
echo.
echo The application will automatically:
echo   • Setup MySQL database
echo   • Start FastAPI backend
echo   • Open desktop interface
echo.

REM Launch application
dotnet run --project "src\App\BizOptimizer.App.csproj" --configuration Release

echo.
echo 🏁 Application completed
pause