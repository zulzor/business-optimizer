# Автоматическая настройка MySQL 8 без запроса пароля
Write-Host "🔧 Настройка MySQL 8 с автоматическим паролем..." -ForegroundColor Green

# Загружаем переменные из .env.mysql8
if (Test-Path ".env.mysql8") {
    Get-Content ".env.mysql8" | ForEach-Object {
        if ($_ -match "^([^#][^=]+)=(.*)$") {
            [Environment]::SetEnvironmentVariable($matches[1], $matches[2], "Process")
        }
    }
} else {
    Write-Host "❌ Файл .env.mysql8 не найден" -ForegroundColor Red
    exit 1
}

$rootPassword = $env:MYSQL_ROOT_PASSWORD
if (-not $rootPassword) {
    Write-Host "❌ MYSQL_ROOT_PASSWORD не найден в .env.mysql8" -ForegroundColor Red
    exit 1
}

# Выполняем SQL команды с паролем из переменной
Write-Host "📝 Выполняем настройку баз данных..." -ForegroundColor Yellow

$sqlCommands = @"
CREATE DATABASE IF NOT EXISTS biznes_optimizer CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE DATABASE IF NOT EXISTS test_biznes_optimizer CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'bizopt_user'@'localhost' IDENTIFIED BY 'bizopt123';
GRANT ALL PRIVILEGES ON biznes_optimizer.* TO 'bizopt_user'@'localhost';
GRANT ALL PRIVILEGES ON test_biznes_optimizer.* TO 'bizopt_user'@'localhost';
FLUSH PRIVILEGES;
SELECT VERSION() as mysql_version;
SHOW DATABASES LIKE '%biznes_optimizer%';
"@

# Выполняем команды через mysql с паролем
$sqlCommands | & "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root --password="$rootPassword" --port=3307

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ MySQL 8 настроен успешно!" -ForegroundColor Green
} else {
    Write-Host "❌ Ошибка настройки MySQL 8" -ForegroundColor Red
}