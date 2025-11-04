from fastapi import APIRouter, Depends, HTTPException, status
from fastapi.responses import FileResponse
from pydantic import BaseModel
from sqlalchemy.orm import Session

from src.database import models
from src.database.database import get_db
from src.schemas import schemas
from src.security import get_current_user
from src.services import reports as reports_service

router = APIRouter(prefix="/reports", tags=["Reports"], dependencies=[Depends(get_current_user)])


class ReportRequest(BaseModel):
    year: int
    month: int


@router.post("/generate", response_model=schemas.MonthlyReport, status_code=status.HTTP_201_CREATED)
def generate_report_endpoint(
    request: ReportRequest,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Запускает генерацию месячного отчета.
    """
    # Проверяем, не был ли уже создан отчет за этот месяц
    existing_report = (
        db.query(models.MonthlyReport)
        .filter(
            models.MonthlyReport.owner_id == current_user.id,
            models.MonthlyReport.year == request.year,
            models.MonthlyReport.month == request.month,
        )
        .first()
    )

    if existing_report:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST, detail="Отчет за этот месяц уже существует"
        )

    file_path = reports_service.generate_monthly_report(
        db, current_user, request.year, request.month
    )

    db_report = models.MonthlyReport(
        year=request.year, month=request.month, file_path=file_path, owner_id=current_user.id
    )
    db.add(db_report)
    db.commit()
    db.refresh(db_report)

    return db_report


@router.get("/", response_model=list[schemas.MonthlyReport])
def get_reports(
    db: Session = Depends(get_db), current_user: models.User = Depends(get_current_user)
):
    """
    Получение списка всех сгенерированных отчетов для текущего пользователя.
    """
    return (
        db.query(models.MonthlyReport)
        .filter(models.MonthlyReport.owner_id == current_user.id)
        .all()
    )


@router.get("/{report_id}/download")
def download_report(
    report_id: int,
    db: Session = Depends(get_db),
    current_user: models.User = Depends(get_current_user),
):
    """
    Скачивание файла отчета.
    """
    db_report = (
        db.query(models.MonthlyReport)
        .filter(
            models.MonthlyReport.id == report_id, models.MonthlyReport.owner_id == current_user.id
        )
        .first()
    )

    if not db_report:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Отчет не найден")

    return FileResponse(
        path=db_report.file_path, media_type="text/csv", filename=db_report.file_path.split("/")[-1]
    )
