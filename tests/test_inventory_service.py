from datetime import datetime, timezone

import pytest

from src.database import models
from src.database.models import TransactionType, UserRole
from src.services import inventory_reports_service


def test_movement_report_aggregates_sales(db_session):
    user = models.User(email="chef@example.com", hashed_password="hashed", role=UserRole.admin)
    db_session.add(user)
    db_session.commit()

    ingredient = models.Ingredient(
        name="Мука",
        unit="кг",
        current_stock=50.0,
        owner_id=user.id,
    )
    db_session.add(ingredient)

    category = models.Category(
        name="Продажи",
        type=TransactionType.income,
        owner_id=user.id,
    )
    db_session.add(category)
    db_session.commit()

    tech_card = models.TechCard(
        name="Хлеб",
        description="",
        output_yield=1.0,
        output_unit="шт",
        owner_id=user.id,
    )
    db_session.add(tech_card)
    db_session.commit()

    tech_card_ingredient = models.TechCardIngredient(
        tech_card_id=tech_card.id,
        ingredient_id=ingredient.id,
        quantity=0.5,
    )
    db_session.add(tech_card_ingredient)
    db_session.commit()

    transaction = models.Transaction(
        description="Хлеб",
        amount=200.0,
        type=TransactionType.income,
        category_id=category.id,
        owner_id=user.id,
        quantity=2,
        timestamp=datetime.now(timezone.utc),
    )
    db_session.add(transaction)
    db_session.commit()

    start = datetime.now(timezone.utc).replace(hour=0, minute=0, second=0, microsecond=0)
    end = start.replace(hour=23, minute=59, second=59)

    report = inventory_reports_service.get_movement_report(
        db=db_session,
        owner_id=user.id,
        start_date=start,
        end_date=end,
    )

    assert len(report.report_data) == 1
    item = report.report_data[0]
    assert item.ingredient_id == ingredient.id
    assert item.ingredient_name == "Мука"
    assert pytest.approx(item.total_consumed) == 1.0  # 0.5 * 2 продажи
