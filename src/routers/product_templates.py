from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user

router = APIRouter(
    prefix="/product-templates",
    tags=["Product Templates"],
    dependencies=[Depends(get_current_user)],
)


@router.post("/", response_model=schemas.ProductTemplate, status_code=status.HTTP_201_CREATED)
def create_product_template(
    template: schemas.ProductTemplateCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Создание нового шаблона продукта.
    """
    db_template = models.ProductTemplate(**template.model_dump(), owner_id=current_user.id)
    db.add(db_template)
    db.commit()
    db.refresh(db_template)
    return db_template


@router.get("/", response_model=list[schemas.ProductTemplate])
def get_product_templates(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    """
    Получение всех шаблонов продуктов для текущего пользователя.
    """
    return (
        db.query(models.ProductTemplate)
        .filter(models.ProductTemplate.owner_id == current_user.id)
        .all()
    )


@router.get("/{template_id}", response_model=schemas.ProductTemplate)
def get_product_template(
    template_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Получение конкретного шаблона продукта.
    """
    db_template = (
        db.query(models.ProductTemplate)
        .filter(
            models.ProductTemplate.id == template_id,
            models.ProductTemplate.owner_id == current_user.id,
        )
        .first()
    )
    if not db_template:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Шаблон не найден")
    return db_template


@router.put("/{template_id}", response_model=schemas.ProductTemplate)
def update_product_template(
    template_id: int,
    template: schemas.ProductTemplateCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Обновление шаблона продукта.
    """
    db_template = (
        db.query(models.ProductTemplate)
        .filter(
            models.ProductTemplate.id == template_id,
            models.ProductTemplate.owner_id == current_user.id,
        )
        .first()
    )

    if not db_template:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Шаблон не найден")

    for key, value in template.model_dump().items():
        setattr(db_template, key, value)

    db.commit()
    db.refresh(db_template)
    return db_template


@router.delete("/{template_id}", status_code=status.HTTP_204_NO_CONTENT)
def delete_product_template(
    template_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Удаление шаблона продукта.
    """
    db_template = (
        db.query(models.ProductTemplate)
        .filter(
            models.ProductTemplate.id == template_id,
            models.ProductTemplate.owner_id == current_user.id,
        )
        .first()
    )

    if not db_template:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Шаблон не найден")

    db.delete(db_template)
    db.commit()
