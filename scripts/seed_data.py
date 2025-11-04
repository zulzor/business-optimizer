# ruff: noqa: E402
import sys
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parents[1]
if str(ROOT_DIR) not in sys.path:
    sys.path.append(str(ROOT_DIR))

from src.database import models
from src.database.database import SessionLocal
from src.security import get_password_hash

DEFAULT_ADMIN = {
    "email": "admin@bizopt.local",
    "password": "admin123",
    "role": models.UserRole.admin,
}

DEFAULT_CATEGORIES = [
    {"name": "Продажи", "type": models.TransactionType.income},
    {"name": "Сырье", "type": models.TransactionType.expense},
    {"name": "Прочее", "type": models.TransactionType.expense},
]


def seed():
    session = SessionLocal()
    try:
        admin = (
            session.query(models.User).filter(models.User.email == DEFAULT_ADMIN["email"]).first()
        )
        if not admin:
            admin = models.User(
                email=DEFAULT_ADMIN["email"],
                hashed_password=get_password_hash(DEFAULT_ADMIN["password"]),
                role=DEFAULT_ADMIN["role"],
            )
            session.add(admin)
            session.flush()
        else:
            admin.role = models.UserRole.admin

        for cfg in DEFAULT_CATEGORIES:
            exists = (
                session.query(models.Category)
                .filter(
                    models.Category.name == cfg["name"],
                    models.Category.owner_id == admin.id,
                )
                .first()
            )
            if not exists:
                category = models.Category(name=cfg["name"], type=cfg["type"], owner_id=admin.id)
                session.add(category)

        session.commit()
        print("Seed data applied successfully.")
    except Exception as exc:  # noqa: BLE001
        session.rollback()
        print(f"Seed failed: {exc}")
        raise
    finally:
        session.close()


if __name__ == "__main__":
    seed()
