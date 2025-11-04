from datetime import datetime
from typing import Optional

from pydantic import BaseModel, ConfigDict

# Импортируем Enum-типы из моделей, чтобы использовать их в схемах
from src.database.models import TransactionType, UserRole

# --- Схемы для Категорий (Category) ---


class CategoryBase(BaseModel):
    name: str
    type: Optional[TransactionType] = TransactionType.expense


class CategoryCreate(CategoryBase):
    pass


class Category(CategoryBase):
    id: int
    owner_id: int

    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Транзакций (Transaction) ---


class TransactionBase(BaseModel):
    description: Optional[str] = None
    amount: float
    quantity: Optional[float] = 1.0


class TransactionCreate(TransactionBase):
    category_id: int


class Transaction(TransactionBase):
    id: int
    timestamp: datetime
    owner_id: int
    category: Category  # Вложенная схема для отображения полной информации о категории
    approved_by: Optional[int] = None

    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Шаблонов Продуктов (ProductTemplate) ---


class ProductTemplateBase(BaseModel):
    name: str
    default_price: Optional[float] = None
    category_id: Optional[int] = None


class ProductTemplateCreate(ProductTemplateBase):
    pass


class ProductTemplate(ProductTemplateBase):
    id: int
    owner_id: int

    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Месячных Отчетов (MonthlyReport) ---


class MonthlyReportBase(BaseModel):
    year: int
    month: int
    file_path: str


class MonthlyReportCreate(MonthlyReportBase):
    pass


class MonthlyReport(MonthlyReportBase):
    id: int
    owner_id: int
    generated_at: datetime

    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Технологических Карт ---


class IngredientBase(BaseModel):
    name: str
    unit: str
    current_stock: float = 0.0


class IngredientCreate(IngredientBase):
    pass


class Ingredient(IngredientBase):
    id: int
    owner_id: int
    model_config = ConfigDict(from_attributes=True)


class TechCardIngredientBase(BaseModel):
    ingredient_id: int
    quantity: float


class TechCardIngredientCreate(TechCardIngredientBase):
    pass


class TechCardIngredient(TechCardIngredientBase):
    id: int
    tech_card_id: int
    ingredient: Ingredient
    model_config = ConfigDict(from_attributes=True)


class TechCardBase(BaseModel):
    name: str
    description: Optional[str] = None
    output_yield: float = 1.0
    output_unit: str = "шт"


class TechCardCreate(TechCardBase):
    ingredients: list[TechCardIngredientCreate]


class TechCard(TechCardBase):
    id: int
    owner_id: int
    ingredients: list[TechCardIngredient] = []
    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Пользователей (User) ---


class UserBase(BaseModel):
    email: str


class UserCreate(UserBase):
    password: str


class User(UserBase):
    id: int
    role: UserRole
    transactions: list[Transaction] = []
    product_templates: list[ProductTemplate] = []
    monthly_reports: list[MonthlyReport] = []
    ingredients: list[Ingredient] = []
    tech_cards: list[TechCard] = []

    model_config = ConfigDict(from_attributes=True)


# --- Схемы для Отчетов по Складу ---


class IngredientMovementReportItem(BaseModel):
    ingredient_id: int
    ingredient_name: str
    total_consumed: float
    unit: str


class IngredientMovementReport(BaseModel):
    start_date: datetime
    end_date: datetime
    report_data: list[IngredientMovementReportItem]
