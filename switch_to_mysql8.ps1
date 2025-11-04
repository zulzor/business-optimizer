# Скрипт переключения на MySQL 8
Write-Host "🔄 Переключение на MySQL 8..." -ForegroundColor Green

# Копируем конфигурацию MySQL 8
if (Test-Path ".env.mysql8") {
    Copy-Item ".env.mysql8" ".env" -Force
    Write-Host "✅ Конфигурация MySQL 8 активирована" -ForegroundColor Green
} else {
    Write-Host "❌ Файл .env.mysql8 не найден" -ForegroundColor Red
    exit 1
}

# Проверяем подключение к MySQL 8
Write-Host "🔍 Проверка подключения к MySQL 8 (порт 3307)..." -ForegroundColor Yellow

try {
    python -c "from src.database.database import engine; from sqlalchemy import text; print('✅ MySQL 8 подключение:', engine.connect().execute(text('SELECT VERSION()')).fetchone()[0])"
    Write-Host "✅ Переключение на MySQL 8 завершено!" -ForegroundColor Green
    Write-Host "🚀 Теперь можно запустить: python start_server.py" -ForegroundColor Cyan
} catch {
    Write-Host "❌ Не удалось подключиться к MySQL 8" -ForegroundColor Red
    Write-Host "Убедитесь что MySQL 8 запущен на порту 3307" -ForegroundColor Yellow
}