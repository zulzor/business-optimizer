import os

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from .database import models
from .database.database import engine
from .routers import (
    admin,
    auth,
    categories,
    desktop,
    ingredients,
    inventory_reports,
    product_templates,
    reports,
    tech_cards,
    transactions,
)

models.Base.metadata.create_all(bind=engine)

app = FastAPI(
    title="Бизнес-оптимизатор API",
    description="API для управления финансами и операциями бизнеса.",
    version="0.0.1",
)


allowed_origins = [
    "http://localhost:3000",
    "http://127.0.0.1:3000",
]

app.add_middleware(
    CORSMiddleware,
    allow_origins=allowed_origins,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(auth.router)
app.include_router(categories.router)
app.include_router(transactions.router)
app.include_router(desktop.router)
if os.getenv("DISABLE_AI", "0") in (None, "", "0", "false", "False", "FALSE"):
    try:
        from .routers import voice
        app.include_router(voice.router)
    except ImportError:
        print("Warning: AI features disabled due to missing dependencies")
app.include_router(admin.router)
app.include_router(product_templates.router)
app.include_router(reports.router)
app.include_router(ingredients.router)
app.include_router(tech_cards.router)
app.include_router(inventory_reports.router)


@app.get("/")
def read_root():
    return {"message": "Добро пожаловать в API Бизнес-оптимизатора"}


@app.get("/health")
def health_check():
    return {"status": "ok"}
