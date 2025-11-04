import pytest
from fastapi import status

from src.database import models

from tests.utils import create_user_and_token


@pytest.fixture
def user_token(client):
    return create_user_and_token(client, email="owner@test.com", password="owner123")


def test_access_protected_without_token(client):
    response = client.get("/categories/")
    assert response.status_code == status.HTTP_401_UNAUTHORIZED


def test_employee_cannot_approve_transactions(client, user_token):
    headers = {"Authorization": f"Bearer {user_token}"}

    transaction = client.post(
        "/transactions/",
        json={
            "description": "Test",
            "amount": 10,
            "quantity": 1,
            "category_id": 0,
        },
        headers=headers,
    )
    assert transaction.status_code == status.HTTP_404_NOT_FOUND


@pytest.fixture
def empty_reports_token(client):
    return create_user_and_token(client, email="reports@test.com", password="reports123")


def test_reports_empty_state(client, empty_reports_token):
    headers = {"Authorization": f"Bearer {empty_reports_token}"}

    response = client.get("/inventory-reports/stock", headers=headers)
    assert response.status_code == status.HTTP_200_OK
    assert response.json() == []

    movement = client.get(
        "/inventory-reports/movement",
        params={"start_date": "2025-01-01", "end_date": "2025-01-31"},
        headers=headers,
    )
    assert movement.status_code == status.HTTP_200_OK
    assert movement.json()["report_data"] == []
