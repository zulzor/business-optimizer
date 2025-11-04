import csv
import os
from datetime import datetime

from sqlalchemy.orm import Session

from src.database import models

REPORTS_DIR = "reports"


def generate_monthly_report(db: Session, user: models.User, year: int, month: int) -> str:
    """
    Генерирует месячный отчет в формате CSV для указанного пользователя.

    - Собирает все транзакции за месяц.
    - Группирует их по доходам и расходам.
    - Создает CSV файл с детализацией и итоговой сводкой.
    - Возвращает путь к созданному файлу.
    """
    # Убедимся, что директория для отчетов существует
    os.makedirs(REPORTS_DIR, exist_ok=True)

    # Определяем имя файла
    file_name = f"report_{user.id}_{year}_{month:02d}.csv"
    file_path = os.path.join(REPORTS_DIR, file_name)

    # Получаем транзакции за указанный период
    start_date = datetime(year, month, 1)
    if month == 12:
        end_date = datetime(year + 1, 1, 1)
    else:
        end_date = datetime(year, month + 1, 1)

    transactions = (
        db.query(models.Transaction)
        .filter(
            models.Transaction.owner_id == user.id,
            models.Transaction.timestamp >= start_date,
            models.Transaction.timestamp < end_date,
        )
        .order_by(models.Transaction.timestamp)
        .all()
    )

    total_income = 0
    total_expense = 0

    with open(file_path, "w", newline="", encoding="utf-8") as csvfile:
        fieldnames = ["Дата", "Описание", "Категория", "Сумма", "Тип"]
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames)

        writer.writeheader()

        for t in transactions:
            transaction_type = t.category.type.value if t.category else ""
            writer.writerow(
                {
                    "Дата": t.timestamp.strftime("%Y-%m-%d %H:%M:%S"),
                    "Описание": t.description,
                    "Категория": t.category.name if t.category else "Без категории",
                    "Сумма": t.amount,
                    "Тип": transaction_type,
                }
            )

            if transaction_type == models.TransactionType.income.value:
                total_income += t.amount
            elif transaction_type in [
                models.TransactionType.expense.value,
                models.TransactionType.utilization.value,
            ]:
                total_expense += t.amount

        # Добавляем итоговую сводку
        writer.writerow({})
        writer.writerow({"Дата": "--- ИТОГОВАЯ СВОДКА ---"})
        writer.writerow({"Дата": "Общий доход", "Сумма": total_income})
        writer.writerow({"Дата": "Общий расход", "Сумма": total_expense})
        writer.writerow({"Дата": "Чистый итог", "Сумма": total_income - total_expense})

    return file_path
