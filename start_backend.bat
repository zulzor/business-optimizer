@echo off
cd /d "C:\Users\jolab\Desktop\biznes-optimizer"
set DATABASE_URL=sqlite:///./alembic_dev.sqlite3
set DISABLE_AI=1
.\.venv\Scripts\python.exe -m uvicorn src.main:app --host 127.0.0.1 --port 8000
