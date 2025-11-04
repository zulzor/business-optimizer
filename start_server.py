#!/usr/bin/env python3
"""Запуск FastAPI сервера"""

import uvicorn
from src.main import app

if __name__ == "__main__":
    print("🚀 Запуск Бизнес-оптимизатор API сервера...")
    print("📊 База данных: MySQL 9.4 (совместимо с MySQL 8)")
    print("🌐 Адрес: http://localhost:8000")
    print("📖 Документация: http://localhost:8000/docs")
    print("⏹️  Остановка: Ctrl+C")
    print("-" * 50)
    
    uvicorn.run(
        "src.main:app",
        host="0.0.0.0",
        port=8000,
        reload=True,
        log_level="info"
    )