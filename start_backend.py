#!/usr/bin/env python3
"""Start backend server with proper environment"""

import os
import sys
import uvicorn

# Set environment variables for MySQL
os.environ["DATABASE_HOSTNAME"] = "localhost"
os.environ["DATABASE_PORT"] = "3307"
os.environ["DATABASE_NAME"] = "biznes_optimizer"
os.environ["DATABASE_USERNAME"] = "bizopt_user"
os.environ["DATABASE_PASSWORD"] = "bizopt123"
os.environ["SECRET_KEY"] = "09d25e094faa6ca2556c818166b7a9563b93f7099f6f0f4caa6cf63b88e8d3e7"
os.environ["ALGORITHM"] = "HS256"
os.environ["ACCESS_TOKEN_EXPIRE_MINUTES"] = "30"
os.environ["DISABLE_AI"] = "1"

print("🚀 Starting BizOptimizer Backend API...")
print("📊 Database: MySQL 8.0 (Port 3307)")
print("🌐 Server: http://127.0.0.1:8000")
print("📖 Docs: http://127.0.0.1:8000/docs")
print("⏹️  Stop: Ctrl+C")
print("-" * 50)

if __name__ == "__main__":
    try:
        uvicorn.run(
            "src.main:app",
            host="127.0.0.1",
            port=8000,
            reload=False,  # Disable reload for stability
            log_level="info"
        )
    except KeyboardInterrupt:
        print("\n👋 Backend server stopped")
    except Exception as e:
        print(f"❌ Backend server error: {e}")
        sys.exit(1)