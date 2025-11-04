from datetime import date, datetime

from fastapi import APIRouter, Depends, Query
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user
from src.services import inventory_reports_service

router = APIRouter(
    prefix="/inventory-reports",
    tags=["Inventory Reports"],
    dependencies=[Depends(get_current_user)],
)


@router.get("/stock", response_model=list[schemas.Ingredient])
def get_current_stock_report(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    """
    Отчет о текущих остатках ингредиентов на складе.
    """
    return db.query(models.Ingredient).filter(models.Ingredient.owner_id == current_user.id).all()


@router.get("/movement", response_model=schemas.IngredientMovementReport)
def get_ingredient_movement_report(
    start_date: date = Query(..., description="Дата начала периода в формате YYYY-MM-DD"),
    end_date: date = Query(..., description="Дата конца периода в формате YYYY-MM-DD"),
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Отчет о движении (расходе) ингредиентов за указанный период.
    """
    # Преобразуем date в datetime для корректной работы с БД
    start_datetime = datetime.combine(start_date, datetime.min.time())
    end_datetime = datetime.combine(end_date, datetime.max.time())

    return inventory_reports_service.get_movement_report(
        db=db, owner_id=current_user.id, start_date=start_datetime, end_date=end_datetime
    )
