from collections import defaultdict
from datetime import datetime

from sqlalchemy.orm import Session

from src.database import models
from src.database.models import TransactionType
from src.schemas import schemas


def get_movement_report(
    db: Session, owner_id: int, start_date: datetime, end_date: datetime
) -> schemas.IngredientMovementReport:
    """
    Формирует отчет о расходе ингредиентов за указанный период на основе
    проданных товаров, связанных с технологическими картами.
    """
    # 1. Найти все транзакции "доход" за период для пользователя
    sales_transactions = (
        db.query(models.Transaction)
        .filter(
            models.Transaction.owner_id == owner_id,
            models.Transaction.type == TransactionType.income,
            models.Transaction.timestamp >= start_date,
            models.Transaction.timestamp <= end_date,
        )
        .all()
    )

    # 2. Использовать defaultdict для удобного суммирования
    ingredient_consumption = defaultdict(
        lambda: {"total_consumed": 0.0, "ingredient_name": "", "unit": ""}
    )

    # 3. Итерировать по транзакциям и агрегировать данные
    for tx in sales_transactions:
        if not tx.description:
            continue

        # Ищем соответствующую тех. карту
        tech_card = (
            db.query(models.TechCard)
            .filter(
                models.TechCard.owner_id == owner_id,
                models.TechCard.name.ilike(f"%{tx.description}%"),
            )
            .first()
        )

        if not tech_card:
            continue

        # Если тех. карта найдена, проходимся по ее ингредиентам
        for tc_ingredient in tech_card.ingredients:
            ingredient = tc_ingredient.ingredient
            consumed_quantity = tc_ingredient.quantity * tx.quantity

            # Суммируем расход
            ingredient_consumption[ingredient.id]["total_consumed"] += consumed_quantity
            # Сохраняем метаданные (имя и единицу измерения)
            ingredient_consumption[ingredient.id]["ingredient_name"] = ingredient.name
            ingredient_consumption[ingredient.id]["unit"] = ingredient.unit

    # 4. Преобразовать агрегированные данные в формат ответа
    report_data = [
        schemas.IngredientMovementReportItem(
            ingredient_id=ing_id,
            ingredient_name=data["ingredient_name"],
            total_consumed=data["total_consumed"],
            unit=data["unit"],
        )
        for ing_id, data in ingredient_consumption.items()
    ]

    return schemas.IngredientMovementReport(
        start_date=start_date, end_date=end_date, report_data=report_data
    )
