-- Скрипт настройки MySQL 8 для проекта Бизнес-оптимизатор
-- Выполните этот скрипт от имени root пользователя MySQL

-- Создание основной базы данных
CREATE DATABASE IF NOT EXISTS biznes_optimizer 
CHARACTER SET utf8mb4 
COLLATE utf8mb4_unicode_ci;

-- Создание тестовой базы данных
CREATE DATABASE IF NOT EXISTS test_biznes_optimizer 
CHARACTER SET utf8mb4 
COLLATE utf8mb4_unicode_ci;

-- Создание пользователя (замените пароль на свой)
CREATE USER IF NOT EXISTS 'bizopt_user'@'localhost' IDENTIFIED BY 'your_secure_password_here';

-- Выдача прав на основную базу
GRANT ALL PRIVILEGES ON biznes_optimizer.* TO 'bizopt_user'@'localhost';

-- Выдача прав на тестовую базу
GRANT ALL PRIVILEGES ON test_biznes_optimizer.* TO 'bizopt_user'@'localhost';

-- Применение изменений
FLUSH PRIVILEGES;

-- Проверка созданных баз
SHOW DATABASES LIKE '%biznes_optimizer%';

-- Проверка пользователя
SELECT User, Host FROM mysql.user WHERE User = 'bizopt_user';