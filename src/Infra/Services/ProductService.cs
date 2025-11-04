using BizOptimizer.Domain.Constants;
using BizOptimizer.Domain.Models;
using BizOptimizer.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.Infra.Services;

public sealed class ProductService
{
    private readonly BizoptDbContext _dbContext;
    private readonly ILogger<ProductService>? _logger;

    public ProductService(BizoptDbContext dbContext, ILogger<ProductService>? logger = null)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<List<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .OrderBy(p => p.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Product?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Name == name, cancellationToken);
    }

    public async Task<Product> UpsertAsync(Product input, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        Product entity;

        if (input.Id > 0)
        {
            entity = await _dbContext.Products.FirstAsync(p => p.Id == input.Id, cancellationToken);
            var normalizedPrice = decimal.Round(input.BasePrice, 2, MidpointRounding.AwayFromZero);
            var normalizedCoef = decimal.Round(input.Coef, 4, MidpointRounding.AwayFromZero);
            
            if (normalizedPrice != entity.BasePrice || normalizedCoef != entity.Coef)
            {
                _dbContext.PriceHistory.Add(new PriceHistory
                {
                    ProductId = entity.Id,
                    OldPrice = entity.BasePrice,
                    NewPrice = normalizedPrice,
                    OldCoef = entity.Coef,
                    NewCoef = normalizedCoef,
                    Source = ExpenseSources.DesktopCatalog,
                    ChangedAt = utcNow,
                });
            }

            entity.Name = input.Name.Trim();
            entity.Unit = input.Unit.Trim();
            entity.Coef = normalizedCoef;
            entity.BasePrice = normalizedPrice;
            entity.Supplier = input.Supplier;
            entity.Note = input.Note;
            entity.UpdatedAt = utcNow;
        }
        else
        {
            entity = new Product
            {
                Name = input.Name.Trim(),
                Unit = input.Unit.Trim(),
                BasePrice = decimal.Round(input.BasePrice, 2, MidpointRounding.AwayFromZero),
                Supplier = input.Supplier,
                Note = input.Note,
                UpdatedAt = utcNow,
            };

            await _dbContext.Products.AddAsync(entity, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null)
        {
            _logger?.LogWarning("Product {Id} not found for delete.", id);
            return;
        }

        _dbContext.Products.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<decimal> GetSuggestedPriceAsync(Product product, decimal coefficient)
    {
        var suggested = PricingService.EffectivePrice(product.BasePrice, product.Unit, coefficient);
        return Task.FromResult(decimal.Round(suggested, 2, MidpointRounding.AwayFromZero));
    }
}
