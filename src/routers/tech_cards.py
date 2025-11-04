from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user

router = APIRouter(
    prefix="/tech-cards", tags=["Tech Cards"], dependencies=[Depends(get_current_user)]
)


@router.post("/", response_model=schemas.TechCard, status_code=status.HTTP_201_CREATED)
def create_tech_card(
    tech_card: schemas.TechCardCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    # Создаем основную тех. карту
    db_tech_card = models.TechCard(
        name=tech_card.name,
        description=tech_card.description,
        output_yield=tech_card.output_yield,
        output_unit=tech_card.output_unit,
        owner_id=current_user.id,
    )
    db.add(db_tech_card)
    db.commit()
    db.refresh(db_tech_card)

    # Добавляем ингредиенты
    for ingredient_data in tech_card.ingredients:
        # Проверяем, что ингредиент существует и принадлежит пользователю
        ingredient = (
            db.query(models.Ingredient)
            .filter(
                models.Ingredient.id == ingredient_data.ingredient_id,
                models.Ingredient.owner_id == current_user.id,
            )
            .first()
        )
        if not ingredient:
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,
                detail=f"Ингредиент с id {ingredient_data.ingredient_id} не найден или не принадлежит вам.",
            )

        db_ingredient = models.TechCardIngredient(
            tech_card_id=db_tech_card.id,
            ingredient_id=ingredient_data.ingredient_id,
            quantity=ingredient_data.quantity,
        )
        db.add(db_ingredient)

    db.commit()
    db.refresh(db_tech_card)
    return db_tech_card


@router.get("/", response_model=list[schemas.TechCard])
def get_tech_cards(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    return db.query(models.TechCard).filter(models.TechCard.owner_id == current_user.id).all()


@router.get("/{tech_card_id}", response_model=schemas.TechCard)
def get_tech_card(
    tech_card_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_tech_card = (
        db.query(models.TechCard)
        .filter(models.TechCard.id == tech_card_id, models.TechCard.owner_id == current_user.id)
        .first()
    )
    if not db_tech_card:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Тех. карта не найдена")
    return db_tech_card


@router.put("/{tech_card_id}", response_model=schemas.TechCard)
def update_tech_card(
    tech_card_id: int,
    tech_card: schemas.TechCardCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_tech_card = (
        db.query(models.TechCard)
        .filter(models.TechCard.id == tech_card_id, models.TechCard.owner_id == current_user.id)
        .first()
    )

    if not db_tech_card:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Тех. карта не найдена")

    # Обновляем основные поля
    db_tech_card.name = tech_card.name
    db_tech_card.description = tech_card.description
    db_tech_card.output_yield = tech_card.output_yield
    db_tech_card.output_unit = tech_card.output_unit

    # Удаляем старые ингредиенты
    db.query(models.TechCardIngredient).filter(
        models.TechCardIngredient.tech_card_id == tech_card_id
    ).delete()

    # Добавляем новые ингредиенты
    for ingredient_data in tech_card.ingredients:
        ingredient = (
            db.query(models.Ingredient)
            .filter(
                models.Ingredient.id == ingredient_data.ingredient_id,
                models.Ingredient.owner_id == current_user.id,
            )
            .first()
        )
        if not ingredient:
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,
                detail=f"Ингредиент с id {ingredient_data.ingredient_id} не найден или не принадлежит вам.",
            )
        db_ingredient = models.TechCardIngredient(
            tech_card_id=db_tech_card.id,
            ingredient_id=ingredient_data.ingredient_id,
            quantity=ingredient_data.quantity,
        )
        db.add(db_ingredient)

    db.commit()
    db.refresh(db_tech_card)
    return db_tech_card


@router.delete("/{tech_card_id}", status_code=status.HTTP_204_NO_CONTENT)
def delete_tech_card(
    tech_card_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_tech_card = (
        db.query(models.TechCard)
        .filter(models.TechCard.id == tech_card_id, models.TechCard.owner_id == current_user.id)
        .first()
    )

    if not db_tech_card:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Тех. карта не найдена")

    # SQLAlchemy должен автоматически удалить связанные TechCardIngredient благодаря relationship
    db.delete(db_tech_card)
    db.commit()
