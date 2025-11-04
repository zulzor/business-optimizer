@echo off
echo Настройка MySQL 8 для проекта Бизнес-оптимизатор
echo.

echo 1. Убедитесь что MySQL 8 сервер запущен
echo 2. Выполните скрипт scripts/setup_mysql.sql от имени root:
echo    mysql -u root -p < scripts/setup_mysql.sql
echo.

echo 3. Скопируйте .env.example в .env и заполните DATABASE_PASSWORD
if not exist .env (
    copy .env.example .env
    echo Файл .env создан из .env.example
) else (
    echo Файл .env уже существует
)

echo.
echo 4. Установите зависимости:
echo    pip install -r requirements.txt
echo.

echo 5. Выполните миграции:
echo    alembic upgrade head
echo.

echo 6. Загрузите начальные данные:
echo    python scripts/seed_data.py
echo.

pause