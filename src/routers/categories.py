from fastapi import APIRouter, Depends, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user

router = APIRouter(prefix="/categories", tags=["Categories"])


@router.post("/", response_model=schemas.Category, status_code=status.HTTP_201_CREATED)
def create_category(
    category: schemas.CategoryCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Создание новой категории (доход/расход) для текущего пользователя.
    """
    db_category = models.Category(**category.model_dump(), owner_id=current_user.id)
    db.add(db_category)
    db.commit()
    db.refresh(db_category)
    return db_category


@router.get("/", response_model=list[schemas.Category])
def read_categories(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    """
    Получение списка всех категорий, принадлежащих текущему пользователю.
    """
    categories = db.query(models.Category).filter(models.Category.owner_id == current_user.id).all()
    return categories
