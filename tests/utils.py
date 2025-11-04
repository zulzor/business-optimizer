from fastapi import status

from src.database import models
from src.database.database import SessionLocal
from src.security import get_password_hash, create_access_token


def create_user_and_token(client, email: str, password: str, role: models.UserRole = models.UserRole.employee) -> str:
    session = SessionLocal()
    try:
        user = session.query(models.User).filter(models.User.email == email).first()
        if not user:
            user = models.User(email=email, hashed_password=get_password_hash(password), role=role)
            session.add(user)
            session.commit()
            session.refresh(user)

        response = client.post(
            "/auth/token",
            data={"username": email, "password": password},
            headers={"content-type": "application/x-www-form-urlencoded"},
        )
        if response.status_code != status.HTTP_200_OK:
            access_token = create_access_token({"sub": email, "role": user.role.value})
            return access_token
        return response.json()["access_token"]
    finally:
        session.close()
