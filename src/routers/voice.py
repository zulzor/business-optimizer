from fastapi import APIRouter, Depends, File, HTTPException, UploadFile, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.database.models import TransactionType
from src.schemas import schemas
from src.security import get_current_user
from src.services import inventory as inventory_service
from src.services import nlp, stt  # Импортируем сервисы

# Ключевые слова для определения действия
UTILIZATION_KEYWORDS = ["утилизировал", "выбросил", "списал"]
SALE_KEYWORDS = ["продал", "продажа"]

router = APIRouter(prefix="/voice", tags=["Voice"], dependencies=[Depends(get_current_user)])


@router.post("/transcribe", response_model=schemas.Transaction)
def transcribe_voice(
    file: UploadFile = File(...),
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Эндпоинт для транскрибации голоса, извлечения сущностей,
    классификации и создания транзакции. Распознает покупки, продажи и утилизацию.
    """
    # ... (код для загрузки и транскрибации аудио остается прежним)
    if not file.content_type.startswith("audio/"):
        raise HTTPException(
            status_code=status.HTTP_415_UNSUPPORTED_MEDIA_TYPE,
            detail="Unsupported file type. Please upload an audio file.",
        )

    audio_bytes = file.read()
    transcribed_text = stt.transcribe(audio_bytes)

    if not transcribed_text:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST, detail="Could not transcribe audio."
        )

    # Шаг 2: Извлечение сущностей
    entities = nlp.extract_entities(transcribed_text)
    item_description = entities.get("item")
    action = entities.get("action", "").lower()
    quantity = entities.get("quantity", 1)  # По умолчанию 1, если количество не распознано

    if not item_description:
        return {
            "transcribed_text": transcribed_text,
            "entities": entities,
            "detail": "Could not determine item from audio.",
        }

    # Шаг 3: Определение типа транзакции и логики
    is_sale = any(keyword in action for keyword in SALE_KEYWORDS)
    is_utilization = any(keyword in action for keyword in UTILIZATION_KEYWORDS)

    final_category = None
    transaction_type = None

    if is_sale:
        # --- ЛОГИКА ПРОДАЖИ ---
        transaction_type = TransactionType.income

        # Ищем или создаем категорию "Продажи"
        sales_category = (
            db.query(models.Category)
            .filter(
                models.Category.name == "Продажи",
                models.Category.owner_id == current_user.id,
                models.Category.type == TransactionType.income,
            )
            .first()
        )
        if not sales_category:
            sales_category = models.Category(
                name="Продажи", owner_id=current_user.id, type=TransactionType.income
            )
            db.add(sales_category)
            # commit будет позже
        final_category = sales_category

        # Проверяем, является ли проданный товар тех. картой
        tech_card = (
            db.query(models.TechCard)
            .filter(
                models.TechCard.name.ilike(f"%{item_description}%"),
                models.TechCard.owner_id == current_user.id,
            )
            .first()
        )

        if tech_card:
            # Списываем ингредиенты со склада
            inventory_service.deduct_stock_for_tech_card(db, tech_card, quantity_sold=quantity)

    elif is_utilization:
        # --- ЛОГИКА УТИЛИЗАЦИИ ---
        transaction_type = TransactionType.utilization
        # Ищем или создаем категорию "Утилизация"
        utilization_category = (
            db.query(models.Category)
            .filter(
                models.Category.name == "Утилизация", models.Category.owner_id == current_user.id
            )
            .first()
        )
        if not utilization_category:
            utilization_category = models.Category(
                name="Утилизация", owner_id=current_user.id, type=TransactionType.utilization
            )
            db.add(utilization_category)
        final_category = utilization_category

    else:
        # --- ЛОГИКА ПОКУПКИ (ПО УМОЛЧАНИЮ) ---
        transaction_type = TransactionType.expense

        # Проверяем, не является ли покупка пополнением запаса ингредиента
        ingredient = (
            db.query(models.Ingredient)
            .filter(
                models.Ingredient.name.ilike(f"%{item_description}%"),
                models.Ingredient.owner_id == current_user.id,
            )
            .first()
        )

        if ingredient:
            # Пополняем остаток
            inventory_service.add_stock(db, ingredient, quantity_added=quantity)

        # Логика для категорий остается прежней
        user_categories = (
            db.query(models.Category)
            .filter(
                models.Category.owner_id == current_user.id,
                models.Category.type == TransactionType.expense,
            )
            .all()
        )
        category_names = [c.name for c in user_categories]

        matched_category_name = nlp.classify_transaction(item_description, category_names)

        if matched_category_name:
            final_category = next(
                (c for c in user_categories if c.name == matched_category_name), None
            )
        else:
            # Если это не пополнение известного ингредиента, можно создать категорию по названию товара
            if not ingredient:
                new_category = models.Category(
                    name=item_description, owner_id=current_user.id, type=TransactionType.expense
                )
                db.add(new_category)
                final_category = new_category
            else:
                # Если это ингредиент, но подходящей категории нет, ищем или создаем категорию "Сырье"
                raw_material_category = (
                    db.query(models.Category)
                    .filter(
                        models.Category.name == "Сырье",
                        models.Category.owner_id == current_user.id,
                        models.Category.type == TransactionType.expense,
                    )
                    .first()
                )
                if not raw_material_category:
                    raw_material_category = models.Category(
                        name="Сырье", owner_id=current_user.id, type=TransactionType.expense
                    )
                    db.add(raw_material_category)
                final_category = raw_material_category

    # Шаг 4: Создание транзакции
    price = entities.get("price")
    if price is None:
        return {
            "transcribed_text": transcribed_text,
            "entities": entities,
            "detail": "Could not determine price/amount. Transaction not created.",
        }

    # Убедимся, что категория была создана/найдена
    if final_category and final_category not in db.new:
        db.flush()  # Получаем ID для новой категории, если она была создана
    else:
        db.commit()  # Коммитим, если были созданы категории Продажи/Утилизация
        db.refresh(final_category)

    new_transaction = models.Transaction(
        description=item_description,
        amount=price,
        type=transaction_type,
        category_id=final_category.id,
        owner_id=current_user.id,
        quantity=quantity,
    )
    db.add(new_transaction)
    db.commit()
    db.refresh(new_transaction)

    return {
        "transcribed_text": transcribed_text,
        "entities": entities,
        "transaction": schemas.Transaction.from_orm(new_transaction),
    }
