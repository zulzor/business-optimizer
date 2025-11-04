from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user

router = APIRouter(
    prefix="/ingredients", tags=["Ingredients"], dependencies=[Depends(get_current_user)]
)


@router.post("/", response_model=schemas.Ingredient, status_code=status.HTTP_201_CREATED)
def create_ingredient(
    ingredient: schemas.IngredientCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_ingredient = models.Ingredient(**ingredient.model_dump(), owner_id=current_user.id)
    db.add(db_ingredient)
    db.commit()
    db.refresh(db_ingredient)
    return db_ingredient


@router.get("/", response_model=list[schemas.Ingredient])
def get_ingredients(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    return db.query(models.Ingredient).filter(models.Ingredient.owner_id == current_user.id).all()


@router.get("/{ingredient_id}", response_model=schemas.Ingredient)
def get_ingredient(
    ingredient_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_ingredient = (
        db.query(models.Ingredient)
        .filter(
            models.Ingredient.id == ingredient_id, models.Ingredient.owner_id == current_user.id
        )
        .first()
    )
    if not db_ingredient:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Ингредиент не найден")
    return db_ingredient


@router.put("/{ingredient_id}", response_model=schemas.Ingredient)
def update_ingredient(
    ingredient_id: int,
    ingredient: schemas.IngredientCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_ingredient = (
        db.query(models.Ingredient)
        .filter(
            models.Ingredient.id == ingredient_id, models.Ingredient.owner_id == current_user.id
        )
        .first()
    )

    if not db_ingredient:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Ингредиент не найден")

    for key, value in ingredient.model_dump().items():
        setattr(db_ingredient, key, value)

    db.commit()
    db.refresh(db_ingredient)
    return db_ingredient


@router.delete("/{ingredient_id}", status_code=status.HTTP_204_NO_CONTENT)
def delete_ingredient(
    ingredient_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_ingredient = (
        db.query(models.Ingredient)
        .filter(
            models.Ingredient.id == ingredient_id, models.Ingredient.owner_id == current_user.id
        )
        .first()
    )

    if not db_ingredient:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Ингредиент не найден")

    db.delete(db_ingredient)
    db.commit()
