from __future__ import annotations

import csv
import json
import sys
from datetime import datetime, timezone
from decimal import Decimal, InvalidOperation
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parents[1]
if str(ROOT_DIR) not in sys.path:
    sys.path.append(str(ROOT_DIR))

from src.database import models
from src.database.database import SessionLocal

PRODUCTS_PATH = Path("data/products_seed_actual.json")
EXPENSES_PATH = Path("data/expenses_seed_actual.csv")
OWNER_EMAIL = "admin@bizopt.local"


def load_json(path: Path):
    text = path.read_text(encoding="utf-8")
    return json.loads(text)


def load_csv(path: Path):
    with path.open(encoding="utf-8", newline="") as handle:
        reader = csv.DictReader(handle)
        for row in reader:
            yield row


def parse_decimal(value, default: Decimal) -> Decimal:
    if value is None:
        return default
    cleaned = str(value).strip().replace(" ", "")
    if not cleaned:
        return default
    cleaned = cleaned.replace(",", ".")
    try:
        return Decimal(cleaned)
    except InvalidOperation:
        return default


def parse_datetime(raw: str) -> datetime:
    dt = datetime.strptime(raw.strip(), "%d.%m.%Y")
    return dt.replace(tzinfo=timezone.utc)


def ensure_products(session: SessionLocal, owner: models.User, products_data: list[dict]) -> dict[str, models.DesktopProduct]:
    product_map: dict[str, models.DesktopProduct] = {}
    for item in products_data:
        name = (item.get("name") or "").strip()
        if not name:
            continue
        product = (
            session.query(models.DesktopProduct)
            .filter(models.DesktopProduct.owner_id == owner.id, models.DesktopProduct.name == name)
            .first()
        )
        if not product:
            product = models.DesktopProduct(
                owner_id=owner.id,
                name=name,
                unit=(item.get("unit") or "шт").strip() or "шт",
                coef=parse_decimal(item.get("coef", 1), Decimal("1")),
                base_price=parse_decimal(item.get("base_price", 0), Decimal("0")),
                supplier=item.get("supplier") or None,
                note=item.get("note") or None,
                updated_at=datetime.now(timezone.utc),
            )
            session.add(product)
            session.flush()
        product_map[name] = product
    session.commit()
    return product_map


def import_expenses(session: SessionLocal, owner: models.User, product_map: dict[str, models.DesktopProduct]):
    created = 0
    for row in load_csv(EXPENSES_PATH):
        name = (row.get("name") or "").strip()
        product = product_map.get(name)
        if not product:
            continue
        ts = parse_datetime(row.get("date", "01.01.2024"))
        qty = parse_decimal(row.get("qty"), Decimal("0"))
        unit_price = parse_decimal(row.get("unit_price"), Decimal("0"))
        coef = parse_decimal(row.get("coef", 1), Decimal("1"))
        total = parse_decimal(row.get("total"), qty * unit_price * coef)
        exists = (
            session.query(models.DesktopExpense)
            .filter(
                models.DesktopExpense.owner_id == owner.id,
                models.DesktopExpense.product_id == product.id,
                models.DesktopExpense.ts == ts,
                models.DesktopExpense.total == total,
            )
            .first()
        )
        if exists:
            continue
        expense = models.DesktopExpense(
            owner_id=owner.id,
            product_id=product.id,
            ts=ts,
            qty=qty,
            unit=product.unit,
            unit_price=unit_price,
            coef=coef,
            total=total,
            source="seed",
            updated_at=ts,
        )
        session.add(expense)
        created += 1
    session.commit()
    return created


def main():
    session = SessionLocal()
    try:
        owner = session.query(models.User).filter(models.User.email == OWNER_EMAIL).first()
        if not owner:
            raise RuntimeError(f"User {OWNER_EMAIL} not found")
        products_data = load_json(PRODUCTS_PATH)
        product_map = ensure_products(session, owner, products_data)
        created = import_expenses(session, owner, product_map)
        print(f"Imported expenses: {created}")
    finally:
        session.close()


if __name__ == "__main__":
    main()
