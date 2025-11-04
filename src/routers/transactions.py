from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.database.models import TransactionType
from src.schemas import schemas
from src.security import get_current_user
from src.services import inventory as inventory_service

router = APIRouter(prefix="/transactions", tags=["Transactions"])


@router.post("/", response_model=schemas.Transaction, status_code=status.HTTP_201_CREATED)
def create_transaction(
    transaction: schemas.TransactionCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Создание новой транзакции для текущего пользователя.
    Если транзакция является доходом (продажей) и товар соотносится с тех. картой,
    происходит автоматическое списание ингредиентов со склада.
    """
    # Проверяем категорию, чтобы определить тип транзакции
    category = (
        db.query(models.Category)
        .filter(
            models.Category.id == transaction.category_id,
            models.Category.owner_id == current_user.id,
        )
        .first()
    )

    if not category:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail=f"Категория с ID {transaction.category_id} не найдена.",
        )

    # Создаем основную транзакцию
    db_transaction = models.Transaction(
        **transaction.model_dump(),
        owner_id=current_user.id,
        type=category.type,  # Явно указываем тип
    )

    # Логика списания/пополнения склада
    if category.type == TransactionType.income and transaction.description:
        tech_card = (
            db.query(models.TechCard)
            .filter(
                models.TechCard.name.ilike(f"%{transaction.description}%"),
                models.TechCard.owner_id == current_user.id,
            )
            .first()
        )

        if tech_card:
            # Списываем ингредиенты, используя количество из транзакции
            inventory_service.deduct_stock_for_tech_card(
                db, tech_card, quantity_sold=transaction.quantity
            )

    elif category.type == TransactionType.expense and transaction.description:
        ingredient = (
            db.query(models.Ingredient)
            .filter(
                models.Ingredient.name.ilike(f"%{transaction.description}%"),
                models.Ingredient.owner_id == current_user.id,
            )
            .first()
        )

        if ingredient:
            # Пополняем остаток ингредиента
            inventory_service.add_stock(db, ingredient, quantity_added=transaction.quantity)

    db.add(db_transaction)
    db.commit()
    db.refresh(db_transaction)
    return db_transaction


@router.get("/", response_model=list[schemas.Transaction])
def read_user_transactions(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    """
    Получение списка всех транзакций, принадлежащих текущему пользователю.
    """
    transactions = (
        db.query(models.Transaction).filter(models.Transaction.owner_id == current_user.id).all()
    )
    return transactions
