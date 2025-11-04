import pytest
from fastapi.testclient import TestClient
from sqlalchemy import create_engine
from sqlalchemy.orm import sessionmaker
from uuid import uuid4

from src.database import models
from src.database.database import Base, get_db
from src.main import app
from src.security import get_password_hash

# Используем тестовую MySQL базу
from src.config import settings

SQLALCHEMY_DATABASE_URL = (
    f"mysql+mysqlconnector://{settings.DATABASE_USERNAME}:{settings.DATABASE_PASSWORD}@"
    f"{settings.DATABASE_HOSTNAME}:{settings.DATABASE_PORT}/test_biznes_optimizer?charset=utf8mb4"
)

engine = create_engine(SQLALCHEMY_DATABASE_URL, pool_pre_ping=True)
TestingSessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)

Base.metadata.create_all(bind=engine)


def override_get_db():
    try:
        db = TestingSessionLocal()
        yield db
    finally:
        db.close()


app.dependency_overrides[get_db] = override_get_db

client = TestClient(app)


def _ensure_user(db):
    user = (
        db.query(models.User)
        .filter(models.User.email == "test@desktop.com")
        .first()
    )
    if user:
        return user

    user = models.User(
        email="test@desktop.com",
        hashed_password=get_password_hash("testpass"),
        role=models.UserRole.admin,
    )
    db.add(user)
    db.commit()
    db.refresh(user)
    return user


def _create_product(headers, name: str | None = None, base_price=100.5, coef=1.0):
    actual_name = name or f"Тестовый товар {uuid4().hex[:8]}"
    payload = {
        "name": actual_name,
        "unit": "кг",
        "base_price": base_price,
        "coef": coef,
        "supplier": "Поставщик",
        "note": "Заметка",
    }
    response = client.post("/desktop/products", json=payload, headers=headers)
    assert response.status_code == 201, response.text
    return response.json()


def _create_expense(headers, product_id, qty=2.5, unit_price=150.75, coef=1.0, source="desktop_test"):
    payload = {
        "product_id": product_id,
        "qty": qty,
        "unit_price": unit_price,
        "coef": coef,
        "source": source,
    }
    response = client.post("/desktop/expenses", json=payload, headers=headers)
    assert response.status_code == 201, response.text
    return response.json()


@pytest.fixture
def test_user():
    db = TestingSessionLocal()
    try:
        return _ensure_user(db)
    finally:
        db.close()


@pytest.fixture
def auth_headers(test_user):
    response = client.post(
        "/auth/token",
        data={"username": test_user.email, "password": "testpass"},
    )
    assert response.status_code == 200, response.text
    token = response.json()["access_token"]
    return {"Authorization": f"Bearer {token}"}


def test_desktop_products_crud(auth_headers):
    created_product = _create_product(auth_headers, coef=1.5)
    product_id = created_product["id"]

    assert created_product["coef"] == pytest.approx(1.5, rel=1e-6)
    assert created_product["base_price"] == pytest.approx(100.5, rel=1e-6)

    response = client.get("/desktop/products", headers=auth_headers)
    assert response.status_code == 200
    products = response.json()
    assert any(p["id"] == product_id for p in products)

    updated_payload = {
        "name": "Обновлённый товар",
        "unit": "шт",
        "base_price": 212.35,
        "coef": 0.5,
        "supplier": "Новый поставщик",
        "note": "Обновлена заметка",
    }
    response = client.put(f"/desktop/products/{product_id}", json=updated_payload, headers=auth_headers)
    assert response.status_code == 200
    updated_product = response.json()
    assert updated_product["name"] == updated_payload["name"]
    assert updated_product["unit"] == updated_payload["unit"]
    assert updated_product["coef"] == pytest.approx(updated_payload["coef"], rel=1e-6)
    assert updated_product["base_price"] == pytest.approx(updated_payload["base_price"], rel=1e-6)

    response = client.delete(f"/desktop/products/{product_id}", headers=auth_headers)
    assert response.status_code == 204


def test_desktop_expenses_crud(auth_headers):
    product = _create_product(auth_headers, base_price=99.9, coef=1.25)
    expense = _create_expense(auth_headers, product_id=product["id"], qty=3, unit_price=120.0, coef=1.1, source="desktop_manual")

    assert expense["product_id"] == product["id"]
    assert expense["qty"] == pytest.approx(3.0, rel=1e-6)
    assert expense["unit_price"] == pytest.approx(120.0, rel=1e-6)
    assert expense["total"] == pytest.approx(3 * 120.0 * 1.1, rel=1e-6)
    assert expense["source"] == "desktop_manual"

    response = client.get("/desktop/expenses", headers=auth_headers)
    assert response.status_code == 200
    expenses = response.json()
    assert any(item["id"] == expense["id"] for item in expenses)

    history_response = client.get(f"/desktop/price-history/{product['id']}", headers=auth_headers)
    assert history_response.status_code == 200
    history_items = history_response.json()
    assert len(history_items) >= 1
    assert history_items[0]["new_price"] == pytest.approx(120.0, rel=1e-6)


def test_desktop_categories(auth_headers):
    response = client.get("/desktop/categories", headers=auth_headers)
    assert response.status_code == 200
    assert isinstance(response.json(), list)


def test_desktop_ingredients(auth_headers):
    response = client.get("/desktop/ingredients", headers=auth_headers)
    assert response.status_code == 200
    assert isinstance(response.json(), list)


def test_desktop_price_history(auth_headers):
    product = _create_product(auth_headers, base_price=10.0, coef=1.0)
    update_payload = {
        "name": product["name"],
        "unit": product["unit"],
        "base_price": 11.5,
        "coef": 1.2,
        "supplier": product.get("supplier"),
        "note": product.get("note"),
    }
    response = client.put(f"/desktop/products/{product['id']}", json=update_payload, headers=auth_headers)
    assert response.status_code == 200

    history_response = client.get(f"/desktop/price-history/{product['id']}", headers=auth_headers)
    assert history_response.status_code == 200
    history = history_response.json()
    assert len(history) >= 1
    assert history[0]["new_price"] == pytest.approx(11.5, rel=1e-6)
    assert history[0]["new_coef"] == pytest.approx(1.2, rel=1e-6)


def test_desktop_sync(auth_headers):
    product = _create_product(auth_headers, base_price=55.0, coef=1.0)
    _create_expense(auth_headers, product_id=product["id"], qty=1.5, unit_price=60.0, coef=1.0)

    response = client.post("/desktop/sync", headers=auth_headers)
    assert response.status_code == 200
    payload = response.json()
    assert payload["status"] == "success"
    stats = payload["statistics"]
    assert stats["products"] >= 1
    assert stats["expenses"] >= 1
    assert stats["price_history"] >= 1


def test_desktop_health(auth_headers):
    response = client.get("/desktop/health", headers=auth_headers)
    assert response.status_code == 200
    health = response.json()
    assert health["status"] == "ok"
    assert health["service"] == "desktop-api"


def test_desktop_api_unauthorized():
    response = client.get("/desktop/products")
    assert response.status_code == 401

    response = client.post("/desktop/products", json={"name": "test"})
    assert response.status_code == 401

    response = client.get("/desktop/expenses")
    assert response.status_code == 401


if __name__ == "__main__":
    pytest.main([__file__, "-v"])
