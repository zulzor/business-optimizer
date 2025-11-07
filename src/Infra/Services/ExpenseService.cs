using System;
using BizOptimizer.Domain.Constants;
using BizOptimizer.Domain.Models;
using BizOptimizer.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.Infra.Services;

public sealed class ExpenseService
{
    private readonly BizoptDbContext _dbContext;
    private readonly ILogger<ExpenseService>? _logger;

    public ExpenseService(BizoptDbContext dbContext, ILogger<ExpenseService>? logger = null)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<List<Expense>> GetExpensesAsync(
        DateTime? start,
        DateTime? end,
        int? productId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Expenses
            .AsNoTracking()
            .Include(e => e.Product)
            .OrderByDescending(e => e.Ts)
            .ThenByDescending(e => e.Id)
            .AsQueryable();

        if (start.HasValue)
        {
            query = query.Where(e => e.Ts >= start.Value);
        }

        if (end.HasValue)
        {
            query = query.Where(e => e.Ts <= end.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(e => e.ProductId == productId.Value);
        }

        return await query.Where(e => !e.IsDeleted).ToListAsync(cancellationToken);
    }

    public async Task<Expense?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Expenses
            .AsNoTracking()
            .Include(e => e.Product)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<Expense> SaveAsync(ExpenseInput input, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == input.ProductId, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Продукт с Id={input.ProductId} не найден в каталоге. Проверьте справочник продуктов.");
        }

        var unit = product.Unit;
        var coef = input.Coef <= 0 ? 1m : input.Coef;
        var qty = input.Qty <= 0 ? 0 : input.Qty;

        var unitPrice = input.UnitPriceOverride.HasValue
            ? decimal.Round(input.UnitPriceOverride.Value, 2, MidpointRounding.AwayFromZero)
            : decimal.Round(PricingService.EffectivePrice(product.BasePrice, unit, coef), 2, MidpointRounding.AwayFromZero);

        var total = decimal.Round(qty * unitPrice * coef, 2, MidpointRounding.AwayFromZero);
        var source = string.IsNullOrWhiteSpace(input.Source) ? ExpenseSources.Desktop : input.Source;

        Expense entity;
        if (input.Id.HasValue)
        {
            entity = await _dbContext.Expenses.FirstAsync(e => e.Id == input.Id.Value, cancellationToken);
            if (entity.IsDeleted)
            {
                entity.IsDeleted = false;
                entity.DeletedAt = null;
            }
            entity.Ts = input.Ts;
            entity.ProductId = product.Id;
            entity.Qty = qty;
            entity.Unit = unit;
            entity.Coef = coef;
            entity.UnitPrice = unitPrice;
            entity.Total = total;
            entity.Source = source;
            entity.UpdatedAt = utcNow;
        }
        else
        {
            entity = new Expense
            {
                Ts = input.Ts,
                ProductId = product.Id,
                Qty = qty,
                Unit = unit,
                Coef = coef,
                UnitPrice = unitPrice,
                Total = total,
                Source = source,
                UpdatedAt = utcNow,
            };

            await _dbContext.Expenses.AddAsync(entity, cancellationToken);
        }

        if (input.UnitPriceOverride.HasValue && unitPrice > 0 && unitPrice != product.BasePrice)
        {
            _dbContext.PriceHistory.Add(new PriceHistory
            {
                ProductId = product.Id,
                OldPrice = product.BasePrice,
                NewPrice = unitPrice,
                Source = ExpenseSources.DesktopManual,
                ChangedAt = input.Ts,
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Expenses.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entity is null)
        {
            _logger?.LogWarning("Expense {Id} not found for delete.", id);
            return;
        }

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ExpenseInput(
    int? Id,
    DateTime Ts,
    int ProductId,
    decimal Qty,
    decimal Coef,
    decimal? UnitPriceOverride,
    string Source);
