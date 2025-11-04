@echo off
echo ========================================
echo   Бизнес-оптимизатор - Автозапуск
echo ========================================
echo.
echo Запуск приложения...
echo Backend API будет запущен автоматически
echo.

dotnet run --project src\App\BizOptimizer.App.csproj -c Release

echo.
echo Приложение завершено.
pause