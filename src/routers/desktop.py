from __future__ import annotations

from datetime import datetime, timezone
from decimal import Decimal, ROUND_HALF_UP
from typing import Optional

from fastapi import APIRouter, Depends, HTTPException, Response, status
from pydantic import BaseModel, ConfigDict
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.security import get_current_user

router = APIRouter(
    prefix="/desktop",
    tags=["Desktop API"],
    dependencies=[Depends(get_current_user)],
)

MONEY_QUANT = Decimal("0.01")
COEF_QUANT = Decimal("0.0001")
QTY_QUANT = Decimal("0.001")
COEF_DEFAULT = Decimal("1.0000")
DEFAULT_SOURCE = "desktop"
CATALOG_SOURCE = "desktop_catalog"


def _as_decimal(value: Optional[Decimal | float | int], quant: Decimal, default: Decimal) -> Decimal:
    if value is None:
        return default
    candidate = value if isinstance(value, Decimal) else Decimal(str(value))
    return candidate.quantize(quant, rounding=ROUND_HALF_UP)


def _normalize_source(source: Optional[str]) -> str:
    candidate = (source or DEFAULT_SOURCE).strip()
    return candidate or DEFAULT_SOURCE


def _utcnow() -> datetime:
    return datetime.now(timezone.utc)


class DesktopProduct(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id: int
    owner_id: int
    name: str
    unit: str
    coef: float
    base_price: float
    supplier: Optional[str] = None
    note: Optional[str] = None
    updated_at: datetime


class DesktopProductCreate(BaseModel):
    name: str
    unit: str
    base_price: float
    coef: float = 1.0
    supplier: Optional[str] = None
    note: Optional[str] = None


class DesktopExpense(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id: int
    owner_id: int
    product_id: int
    ts: datetime
    qty: float
    unit: str
    unit_price: float
    coef: float
    total: float
    source: str
    updated_at: datetime
    is_deleted: bool
    deleted_at: Optional[datetime] = None


class DesktopExpenseCreate(BaseModel):
    product_id: int
    qty: float
    ts: Optional[datetime] = None
    unit: Optional[str] = None
    unit_price: Optional[float] = None
    coef: Optional[float] = None
    source: str = DEFAULT_SOURCE


class DesktopPriceHistory(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id: int
    owner_id: int
    product_id: int
    old_price: Optional[float] = None
    new_price: float
    old_coef: Optional[float] = None
    new_coef: float
    source: str
    changed_at: datetime


class DesktopPriceHistoryCreate(BaseModel):
    product_id: int
    new_price: float
    new_coef: float = 1.0
    old_price: Optional[float] = None
    old_coef: Optional[float] = None
    source: str = DEFAULT_SOURCE
    changed_at: Optional[datetime] = None


def _get_product_or_404(db: Session, owner_id: int, product_id: int) -> models.DesktopProduct:
    product = (
        db.query(models.DesktopProduct)
        .filter(
            models.DesktopProduct.owner_id == owner_id,
            models.DesktopProduct.id == product_id,
        )
        .first()
    )
    if product is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Товар не найден")
    return product


# Products API


@router.get("/products", response_model=list[DesktopProduct])
def get_products(
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает список товаров, доступных пользователю настольного приложения."""
    return (
        db.query(models.DesktopProduct)
        .filter(models.DesktopProduct.owner_id == current_user.id)
        .order_by(models.DesktopProduct.name)
        .all()
    )


@router.post("/products", response_model=DesktopProduct, status_code=status.HTTP_201_CREATED)
def create_product(
    product: DesktopProductCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Создаёт новый товар и синхронизирует каталоги Desktop приложения."""
    name = product.name.strip()
    unit = product.unit.strip()
    if not name or not unit:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Название и единица измерения обязательны")

    duplicate = (
        db.query(models.DesktopProduct)
        .filter(
            models.DesktopProduct.owner_id == current_user.id,
            models.DesktopProduct.name == name,
        )
        .first()
    )
    if duplicate:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Товар с таким названием уже существует")

    coef = _as_decimal(product.coef if product.coef > 0 else None, COEF_QUANT, COEF_DEFAULT)
    base_price = _as_decimal(product.base_price, MONEY_QUANT, Decimal("0.00"))

    db_product = models.DesktopProduct(
        owner_id=current_user.id,
        name=name,
        unit=unit,
        coef=coef,
        base_price=base_price,
        supplier=product.supplier.strip() if product.supplier else None,
        note=product.note.strip() if product.note else None,
        updated_at=_utcnow(),
    )

    db.add(db_product)
    db.commit()
    db.refresh(db_product)
    return db_product


@router.put("/products/{product_id}", response_model=DesktopProduct)
def update_product(
    product_id: int,
    product: DesktopProductCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Обновляет товар и фиксирует изменения в истории цен."""
    db_product = _get_product_or_404(db, current_user.id, product_id)

    name = product.name.strip()
    unit = product.unit.strip()
    if not name or not unit:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Название и единица измерения обязательны")

    duplicate = (
        db.query(models.DesktopProduct)
        .filter(
            models.DesktopProduct.owner_id == current_user.id,
            models.DesktopProduct.name == name,
            models.DesktopProduct.id != product_id,
        )
        .first()
    )
    if duplicate:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Товар с таким названием уже существует")

    new_coef = _as_decimal(product.coef if product.coef > 0 else None, COEF_QUANT, COEF_DEFAULT)
    new_price = _as_decimal(product.base_price, MONEY_QUANT, Decimal("0.00"))
    old_price = db_product.base_price
    old_coef = db_product.coef

    db_product.name = name
    db_product.unit = unit
    db_product.coef = new_coef
    db_product.base_price = new_price
    db_product.supplier = product.supplier.strip() if product.supplier else None
    db_product.note = product.note.strip() if product.note else None
    db_product.updated_at = _utcnow()

    if new_price != old_price or new_coef != old_coef:
        db.add(
            models.DesktopPriceHistory(
                owner_id=current_user.id,
                product_id=db_product.id,
                old_price=old_price,
                new_price=new_price,
                old_coef=old_coef,
                new_coef=new_coef,
                source=CATALOG_SOURCE,
                changed_at=_utcnow(),
            )
        )

    db.commit()
    db.refresh(db_product)
    return db_product


@router.delete("/products/{product_id}", status_code=status.HTTP_204_NO_CONTENT)
def delete_product(
    product_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Удаляет товар вместе со связанными расходами и историей цен."""
    db_product = _get_product_or_404(db, current_user.id, product_id)
    db.delete(db_product)
    db.commit()
    return Response(status_code=status.HTTP_204_NO_CONTENT)


# Expenses API


@router.get("/expenses", response_model=list[DesktopExpense])
def get_expenses(
    include_deleted: bool = False,
    updated_after: Optional[datetime] = None,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает список расходов пользователя."""
    query = (
        db.query(models.DesktopExpense)
        .filter(models.DesktopExpense.owner_id == current_user.id)
        .order_by(models.DesktopExpense.ts.desc(), models.DesktopExpense.id.desc())
    )
    if not include_deleted:
        query = query.filter(models.DesktopExpense.is_deleted.is_(False))
    if updated_after:
        query = query.filter(models.DesktopExpense.updated_at >= updated_after)
    return query.all()


@router.post("/expenses", response_model=DesktopExpense, status_code=status.HTTP_201_CREATED)
def create_expense(
    expense: DesktopExpenseCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Создаёт запись расхода и при необходимости обновляет цену товара."""
    if expense.qty <= 0:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Количество должно быть больше нуля")

    product = _get_product_or_404(db, current_user.id, expense.product_id)

    ts = expense.ts or _utcnow()
    qty = _as_decimal(expense.qty, QTY_QUANT, Decimal("0"))
    if qty <= 0:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Количество должно быть больше нуля")

    unit = (expense.unit or product.unit).strip() or product.unit
    coef = _as_decimal(expense.coef if expense.coef and expense.coef > 0 else product.coef, COEF_QUANT, COEF_DEFAULT)
    unit_price = _as_decimal(expense.unit_price if expense.unit_price and expense.unit_price > 0 else product.base_price,
                             MONEY_QUANT,
                             product.base_price)
    total = (qty * unit_price * coef).quantize(MONEY_QUANT, rounding=ROUND_HALF_UP)
    source = _normalize_source(expense.source)

    old_price = product.base_price
    old_coef = product.coef

    db_expense = models.DesktopExpense(
        owner_id=current_user.id,
        product_id=product.id,
        ts=ts,
        qty=qty,
        unit=unit,
        unit_price=unit_price,
        coef=coef,
        total=total,
        source=source,
        updated_at=_utcnow(),
        is_deleted=False,
        deleted_at=None,
    )
    db.add(db_expense)

    if unit_price != old_price or coef != old_coef:
        db.add(
            models.DesktopPriceHistory(
                owner_id=current_user.id,
                product_id=product.id,
                old_price=old_price,
                new_price=unit_price,
                old_coef=old_coef,
                new_coef=coef,
                source=source,
                changed_at=ts,
            )
        )
        product.base_price = unit_price
        product.coef = coef

    product.updated_at = _utcnow()

    db.commit()
    db.refresh(db_expense)
    return db_expense


@router.put("/expenses/{expense_id}", response_model=DesktopExpense)
def update_expense(
    expense_id: int,
    expense: DesktopExpenseCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_expense = (
        db.query(models.DesktopExpense)
        .filter(
            models.DesktopExpense.owner_id == current_user.id,
            models.DesktopExpense.id == expense_id,
        )
        .first()
    )
    if db_expense is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Расход не найден")

    product = _get_product_or_404(db, current_user.id, expense.product_id)

    ts = expense.ts or db_expense.ts
    qty = _as_decimal(expense.qty, QTY_QUANT, Decimal("0"))
    if qty <= 0:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="Количество должно быть больше нуля")

    unit = (expense.unit or product.unit).strip() or product.unit
    coef = _as_decimal(expense.coef if expense.coef and expense.coef > 0 else product.coef, COEF_QUANT, COEF_DEFAULT)
    unit_price = _as_decimal(expense.unit_price if expense.unit_price and expense.unit_price > 0 else product.base_price,
                             MONEY_QUANT,
                             product.base_price)
    total = (qty * unit_price * coef).quantize(MONEY_QUANT, rounding=ROUND_HALF_UP)
    source = _normalize_source(expense.source)

    db_expense.product_id = product.id
    db_expense.ts = ts
    db_expense.qty = qty
    db_expense.unit = unit
    db_expense.unit_price = unit_price
    db_expense.coef = coef
    db_expense.total = total
    db_expense.source = source
    db_expense.updated_at = _utcnow()

    db.commit()
    db.refresh(db_expense)
    return db_expense


@router.delete("/expenses/{expense_id}", status_code=status.HTTP_204_NO_CONTENT)
def delete_expense(
    expense_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_expense = (
        db.query(models.DesktopExpense)
        .filter(
            models.DesktopExpense.owner_id == current_user.id,
            models.DesktopExpense.id == expense_id,
        )
        .first()
    )
    if db_expense is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Расход не найден")

    db_expense.is_deleted = True
    db_expense.deleted_at = _utcnow()
    db_expense.updated_at = _utcnow()

    db.commit()
    return Response(status_code=status.HTTP_204_NO_CONTENT)


@router.post("/expenses/{expense_id}/restore", response_model=DesktopExpense)
def restore_expense(
    expense_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_expense = (
        db.query(models.DesktopExpense)
        .filter(
            models.DesktopExpense.owner_id == current_user.id,
            models.DesktopExpense.id == expense_id,
        )
        .first()
    )
    if db_expense is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Расход не найден")

    db_expense.is_deleted = False
    db_expense.deleted_at = None
    db_expense.updated_at = _utcnow()
    db.commit()
    db.refresh(db_expense)
    return db_expense


@router.delete("/expenses/{expense_id}/purge", status_code=status.HTTP_204_NO_CONTENT)
def purge_expense(
    expense_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    db_expense = (
        db.query(models.DesktopExpense)
        .filter(
            models.DesktopExpense.owner_id == current_user.id,
            models.DesktopExpense.id == expense_id,
        )
        .first()
    )
    if db_expense is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Расход не найден")

    db.delete(db_expense)
    db.commit()
    return Response(status_code=status.HTTP_204_NO_CONTENT)


# Price history API


@router.get("/price-history/{product_id}", response_model=list[DesktopPriceHistory])
def get_price_history(
    product_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает историю изменения цен и коэффициентов для товара."""
    _get_product_or_404(db, current_user.id, product_id)
    return (
        db.query(models.DesktopPriceHistory)
        .filter(
            models.DesktopPriceHistory.owner_id == current_user.id,
            models.DesktopPriceHistory.product_id == product_id,
        )
        .order_by(models.DesktopPriceHistory.changed_at.desc(), models.DesktopPriceHistory.id.desc())
        .all()
    )


@router.post("/price-history", response_model=DesktopPriceHistory, status_code=status.HTTP_201_CREATED)
def create_price_history(
    payload: DesktopPriceHistoryCreate,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Фиксирует историю изменения цены товара."""
    product = _get_product_or_404(db, current_user.id, payload.product_id)

    new_price = _as_decimal(payload.new_price, MONEY_QUANT, product.base_price)
    new_coef = _as_decimal(payload.new_coef if payload.new_coef > 0 else None, COEF_QUANT, COEF_DEFAULT)
    history = models.DesktopPriceHistory(
        owner_id=current_user.id,
        product_id=product.id,
        old_price=_as_decimal(payload.old_price, MONEY_QUANT, product.base_price),
        new_price=new_price,
        old_coef=_as_decimal(payload.old_coef, COEF_QUANT, product.coef),
        new_coef=new_coef,
        source=_normalize_source(payload.source),
        changed_at=payload.changed_at or _utcnow(),
    )

    db.add(history)
    db.commit()
    db.refresh(history)
    return history


# Сопутствующие справочники (для обратной совместимости с текущим Desktop-клиентом)


@router.get("/categories", response_model=list)
def get_categories(
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает категории транзакций пользователя."""
    categories = (
        db.query(models.Category)
        .filter(models.Category.owner_id == current_user.id)
        .all()
    )

    return [
        {
            "id": cat.id,
            "name": cat.name,
            "type": cat.type.value,
            "owner_id": cat.owner_id,
        }
        for cat in categories
    ]


@router.get("/ingredients", response_model=list)
def get_ingredients(
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает список ингредиентов пользователя."""
    ingredients = (
        db.query(models.Ingredient)
        .filter(models.Ingredient.owner_id == current_user.id)
        .all()
    )

    return [
        {
            "id": ing.id,
            "name": ing.name,
            "unit": ing.unit,
            "current_stock": ing.current_stock,
            "owner_id": ing.owner_id,
        }
        for ing in ingredients
    ]


# Синхронизация и проверки


@router.post("/sync")
def sync_data(
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """Возвращает статистику по данным Desktop клиента."""
    products_count = (
        db.query(models.DesktopProduct)
        .filter(models.DesktopProduct.owner_id == current_user.id)
        .count()
    )
    expenses_count = (
        db.query(models.DesktopExpense)
        .filter(models.DesktopExpense.owner_id == current_user.id)
        .count()
    )
    categories_count = (
        db.query(models.Category)
        .filter(models.Category.owner_id == current_user.id)
        .count()
    )
    ingredients_count = (
        db.query(models.Ingredient)
        .filter(models.Ingredient.owner_id == current_user.id)
        .count()
    )
    history_count = (
        db.query(models.DesktopPriceHistory)
        .filter(models.DesktopPriceHistory.owner_id == current_user.id)
        .count()
    )

    return {
        "status": "success",
        "message": "Синхронизация выполнена успешно",
        "timestamp": _utcnow(),
        "statistics": {
            "products": products_count,
            "expenses": expenses_count,
            "categories": categories_count,
            "ingredients": ingredients_count,
            "price_history": history_count,
        },
    }


@router.get("/health")
def desktop_health():
    """Health-check Desktop API."""
    return {
        "status": "ok",
        "service": "desktop-api",
        "timestamp": _utcnow(),
        "version": "1.0.0",
    }
