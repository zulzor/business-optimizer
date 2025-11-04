#!/usr/bin/env python3
"""Test script for backend startup"""

import os
import sys
from pathlib import Path

# Set environment variables
os.environ["DATABASE_HOSTNAME"] = "localhost"
os.environ["DATABASE_PORT"] = "3307"
os.environ["DATABASE_NAME"] = "biznes_optimizer"
os.environ["DATABASE_USERNAME"] = "bizopt_user"
os.environ["DATABASE_PASSWORD"] = "bizopt123"
os.environ["SECRET_KEY"] = "09d25e094faa6ca2556c818166b7a9563b93f7099f6f0f4caa6cf63b88e8d3e7"
os.environ["ALGORITHM"] = "HS256"
os.environ["ACCESS_TOKEN_EXPIRE_MINUTES"] = "30"
os.environ["DISABLE_AI"] = "1"

print("🧪 Testing backend components...")

# Test 1: Import modules
try:
    import fastapi
    import uvicorn
    import sqlalchemy
    import pymysql
    print("✅ All required modules imported successfully")
except ImportError as e:
    print(f"❌ Import error: {e}")
    sys.exit(1)

# Test 2: Test database connection
try:
    from src.database.database import engine
    with engine.connect() as conn:
        result = conn.execute(sqlalchemy.text("SELECT 1"))
        print("✅ Database connection successful")
except Exception as e:
    print(f"❌ Database connection failed: {e}")
    sys.exit(1)

# Test 3: Test FastAPI app creation
try:
    from src.main import app
    print("✅ FastAPI app created successfully")
except Exception as e:
    print(f"❌ FastAPI app creation failed: {e}")
    sys.exit(1)

# Test 4: Test health endpoint
try:
    from fastapi.testclient import TestClient
    client = TestClient(app)
    response = client.get("/health")
    if response.status_code == 200:
        print("✅ Health endpoint working")
    else:
        print(f"❌ Health endpoint failed: {response.status_code}")
except Exception as e:
    print(f"❌ Health endpoint test failed: {e}")

print("🎉 Backend test completed!")
print("🚀 You can now start the server with: uvicorn src.main:app --host 127.0.0.1 --port 8000")