from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_admin_user

router = APIRouter(prefix="/admin", tags=["Admin"], dependencies=[Depends(get_current_admin_user)])


@router.get("/transactions/pending", response_model=list[schemas.Transaction])
def get_pending_transactions(db: Session = Depends(get_db)):
    """
    Получение списка всех транзакций, ожидающих утверждения.
    Доступно только администраторам.
    """
    pending_transactions = (
        db.query(models.Transaction).filter(models.Transaction.approved_by.is_(None)).all()
    )
    return pending_transactions


@router.post("/transactions/{transaction_id}/approve", response_model=schemas.Transaction)
def approve_transaction(
    transaction_id: int,
    db: Session = Depends(get_db),
    admin_user: models.User = Depends(get_current_admin_user),
):
    """
    Утверждение транзакции администратором.
    - Находит транзакцию по ID.
    - Устанавливает `approved_by` в ID текущего администратора.
    """
    transaction = (
        db.query(models.Transaction).filter(models.Transaction.id == transaction_id).first()
    )

    if not transaction:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Транзакция не найдена")

    if transaction.approved_by is not None:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST, detail="Эта транзакция уже была утверждена"
        )

    transaction.approved_by = admin_user.id
    db.commit()
    db.refresh(transaction)

    return transaction
