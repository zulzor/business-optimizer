import enum

from sqlalchemy import (
    Column,
    DateTime,
    Enum,
    Float,
    ForeignKey,
    Integer,
    Numeric,
    String,
    Text,
    UniqueConstraint,
    func,
    Boolean,
)
from sqlalchemy.orm import relationship

from .database import Base


class UserRole(str, enum.Enum):
    admin = "admin"
    employee = "employee"


class TransactionType(str, enum.Enum):
    income = "income"
    expense = "expense"
    utilization = "utilization"


class User(Base):
    __tablename__ = "users"

    id = Column(Integer, primary_key=True, index=True)
    email = Column(String(255), unique=True, index=True, nullable=False)
    hashed_password = Column(String(255), nullable=False)
    role = Column(Enum(UserRole), nullable=False, default=UserRole.employee)

    # Связи
    transactions = relationship(
        "Transaction", back_populates="owner", foreign_keys="[Transaction.owner_id]"
    )
    approved_transactions = relationship(
        "Transaction", back_populates="approver", foreign_keys="[Transaction.approved_by]"
    )
    categories = relationship("Category", back_populates="owner")
    product_templates = relationship("ProductTemplate", back_populates="owner")
    monthly_reports = relationship("MonthlyReport", back_populates="owner")
    ingredients = relationship("Ingredient", back_populates="owner")
    tech_cards = relationship("TechCard", back_populates="owner")
    desktop_products = relationship("DesktopProduct", back_populates="owner")
    desktop_expenses = relationship("DesktopExpense", back_populates="owner")
    desktop_price_history = relationship("DesktopPriceHistory", back_populates="owner")


class Category(Base):
    __tablename__ = "categories"

    id = Column(Integer, primary_key=True, index=True)
    name = Column(String(255), nullable=False)
    type = Column(Enum(TransactionType), nullable=False, default=TransactionType.expense)
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)

    owner = relationship("User", back_populates="categories")
    transactions = relationship("Transaction", back_populates="category")


class Transaction(Base):
    __tablename__ = "transactions"

    id = Column(Integer, primary_key=True, index=True)
    description = Column(String(500), index=True)
    amount = Column(Float, nullable=False)
    timestamp = Column(DateTime(timezone=True), server_default=func.now())
    type = Column(Enum(TransactionType), nullable=False)
    quantity = Column(Float, nullable=False, default=1.0)

    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)
    category_id = Column(Integer, ForeignKey("categories.id"), nullable=False)
    approved_by = Column(Integer, ForeignKey("users.id"), nullable=True)

    owner = relationship("User", back_populates="transactions", foreign_keys=[owner_id])
    category = relationship("Category", back_populates="transactions")
    approver = relationship(
        "User", back_populates="approved_transactions", foreign_keys=[approved_by]
    )


class ProductTemplate(Base):
    __tablename__ = "product_templates"

    id = Column(Integer, primary_key=True, index=True)
    name = Column(String(255), nullable=False, index=True)
    default_price = Column(Float, nullable=True)

    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)
    category_id = Column(Integer, ForeignKey("categories.id"), nullable=True)

    owner = relationship("User", back_populates="product_templates")
    category = relationship("Category")


class MonthlyReport(Base):
    __tablename__ = "monthly_reports"

    id = Column(Integer, primary_key=True, index=True)
    year = Column(Integer, nullable=False)
    month = Column(Integer, nullable=False)
    file_path = Column(String(500), nullable=False)
    generated_at = Column(DateTime(timezone=True), server_default=func.now())

    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)
    owner = relationship("User", back_populates="monthly_reports")


# --- Модели для технологических карт ---


class Ingredient(Base):
    __tablename__ = "ingredients"
    id = Column(Integer, primary_key=True, index=True)
    name = Column(String(255), nullable=False, index=True)
    unit = Column(String(32), nullable=False)  # кг, л, шт
    current_stock = Column(Float, nullable=False, default=0.0)
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)

    owner = relationship("User", back_populates="ingredients")


class TechCard(Base):
    __tablename__ = "tech_cards"
    id = Column(Integer, primary_key=True, index=True)
    name = Column(String(255), nullable=False, index=True)
    description = Column(Text, nullable=True)
    output_yield = Column(Float, nullable=False, default=1.0)
    output_unit = Column(String(32), nullable=False, default="шт")
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False)

    owner = relationship("User", back_populates="tech_cards")
    ingredients = relationship("TechCardIngredient", back_populates="tech_card")


class TechCardIngredient(Base):
    __tablename__ = "tech_card_ingredients"
    id = Column(Integer, primary_key=True, index=True)
    tech_card_id = Column(Integer, ForeignKey("tech_cards.id"), nullable=False)
    ingredient_id = Column(Integer, ForeignKey("ingredients.id"), nullable=False)
    quantity = Column(Float, nullable=False)

    tech_card = relationship("TechCard", back_populates="ingredients")
    ingredient = relationship("Ingredient")


class DesktopProduct(Base):
    __tablename__ = "desktop_products"
    __table_args__ = (
        UniqueConstraint("owner_id", "name", name="uq_desktop_products_owner_name"),
    )

    id = Column(Integer, primary_key=True, index=True)
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False, index=True)
    name = Column(String(256), nullable=False)
    unit = Column(String(32), nullable=False)
    coef = Column(Numeric(10, 4), nullable=False, default=1)
    base_price = Column(Numeric(18, 2), nullable=False, default=0)
    supplier = Column(String(256), nullable=True)
    note = Column(Text, nullable=True)
    is_deleted = Column(Boolean, nullable=False, default=False)
    deleted_at = Column(DateTime(timezone=True), nullable=True)
    remote_id = Column(Integer, index=True, nullable=True)
    updated_at = Column(
        DateTime(timezone=True),
        server_default=func.now(),
        onupdate=func.now(),
        nullable=False,
    )

    owner = relationship("User", back_populates="desktop_products")
    expenses = relationship(
        "DesktopExpense",
        back_populates="product",
        cascade="all, delete-orphan",
        passive_deletes=True,
    )
    price_history = relationship(
        "DesktopPriceHistory",
        back_populates="product",
        cascade="all, delete-orphan",
        passive_deletes=True,
    )


class DesktopExpense(Base):
    __tablename__ = "desktop_expenses"

    id = Column(Integer, primary_key=True, index=True)
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False, index=True)
    product_id = Column(
        Integer,
        ForeignKey("desktop_products.id", ondelete="CASCADE"),
        nullable=False,
        index=True,
    )
    ts = Column(DateTime(timezone=True), server_default=func.now(), nullable=False, index=True)
    qty = Column(Numeric(18, 3), nullable=False)
    unit = Column(String(32), nullable=False)
    unit_price = Column(Numeric(18, 2), nullable=False)
    coef = Column(Numeric(10, 4), nullable=False, default=1)
    total = Column(Numeric(18, 2), nullable=False)
    source = Column(String(64), nullable=False, default="desktop")
    updated_at = Column(
        DateTime(timezone=True),
        server_default=func.now(),
        onupdate=func.now(),
        nullable=False,
    )
    is_deleted = Column(Boolean, nullable=False, default=False)
    deleted_at = Column(DateTime(timezone=True), nullable=True)
    remote_id = Column(Integer, index=True, nullable=True)

    owner = relationship("User", back_populates="desktop_expenses")
    product = relationship("DesktopProduct", back_populates="expenses")


class DesktopPriceHistory(Base):
    __tablename__ = "desktop_price_history"

    id = Column(Integer, primary_key=True, index=True)
    owner_id = Column(Integer, ForeignKey("users.id"), nullable=False, index=True)
    product_id = Column(
        Integer,
        ForeignKey("desktop_products.id", ondelete="CASCADE"),
        nullable=False,
        index=True,
    )
    old_price = Column(Numeric(18, 2), nullable=True)
    new_price = Column(Numeric(18, 2), nullable=False)
    old_coef = Column(Numeric(10, 4), nullable=True)
    new_coef = Column(Numeric(10, 4), nullable=False)
    source = Column(String(64), nullable=False, default="desktop")
    changed_at = Column(
        DateTime(timezone=True),
        server_default=func.now(),
        nullable=False,
        index=True,
    )

    owner = relationship("User", back_populates="desktop_price_history")
    product = relationship("DesktopProduct", back_populates="price_history")
