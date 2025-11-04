from fastapi import HTTPException, status
from sqlalchemy.orm import Session

from src.database import models


def deduct_stock_for_tech_card(db: Session, tech_card: models.TechCard, quantity_sold: int = 1):
    """
    Списывает ингредиенты со склада на основе проданного блюда по тех. карте.

    - Проверяет достаточность остатков для каждого ингредиента.
    - Если остатков недостаточно, вызывает HTTPException.
    - Если все в порядке, уменьшает остатки.
    """
    for item in tech_card.ingredients:
        ingredient = item.ingredient
        required_quantity = item.quantity * quantity_sold

        if ingredient.current_stock < required_quantity:
            raise HTTPException(
                status_code=status.HTTP_409_CONFLICT,  # 409 Conflict
                detail=f"Недостаточно ингредиента '{ingredient.name}' на складе. "
                f"Требуется: {required_quantity} {ingredient.unit}, "
                f"в наличии: {ingredient.current_stock} {ingredient.unit}.",
            )

        ingredient.current_stock -= required_quantity

    # Коммит изменений будет происходить в роутере после успешного создания транзакции


def add_stock(db: Session, ingredient: models.Ingredient, quantity_added: float):
    """
    Увеличивает остаток указанного ингредиента на складе.

    :param db: Сессия базы данных.
    :param ingredient: Объект ингредиента, который нужно пополнить.
    :param quantity_added: Количество, которое нужно добавить к остатку.
    """
    ingredient.current_stock += quantity_added
    # Коммит будет выполнен в вызывающем роутере.
