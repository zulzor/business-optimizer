from fastapi import status


def register_and_login(client, email="user@example.com", password="secret123"):
    register_response = client.post("/auth/register", json={"email": email, "password": password})
    assert register_response.status_code == status.HTTP_201_CREATED

    token_response = client.post("/auth/token", data={"username": email, "password": password})
    assert token_response.status_code == status.HTTP_200_OK
    token_data = token_response.json()
    assert "access_token" in token_data
    return token_data["access_token"]


def test_register_and_login_returns_jwt(client):
    token = register_and_login(client)
    assert isinstance(token, str) and token


def test_create_and_list_categories(client):
    token = register_and_login(client, email="owner@example.com")
    headers = {"Authorization": f"Bearer {token}"}

    create_response = client.post(
        "/categories/", json={"name": "Закупки", "type": "expense"}, headers=headers
    )
    assert create_response.status_code == status.HTTP_201_CREATED
    category = create_response.json()
    assert category["name"] == "Закупки"
    assert category["type"] == "expense"

    list_response = client.get("/categories/", headers=headers)
    assert list_response.status_code == status.HTTP_200_OK
    categories = list_response.json()
    assert len(categories) == 1
    assert categories[0]["name"] == "Закупки"
