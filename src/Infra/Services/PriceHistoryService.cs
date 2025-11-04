using BizOptimizer.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace BizOptimizer.Infra.Services;

public sealed class PriceHistoryService
{
    private readonly BizoptDbContext _dbContext;

    public PriceHistoryService(BizoptDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<PriceHistory>> GetAsync(
        DateTime? start,
        DateTime? end,
        int? productId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PriceHistory
            .AsNoTracking()
            .Include(p => p.Product)
            .OrderByDescending(p => p.ChangedAt)
            .ThenByDescending(p => p.Id)
            .AsQueryable();

        if (start.HasValue)
        {
            query = query.Where(p => p.ChangedAt >= start.Value);
        }

        if (end.HasValue)
        {
            query = query.Where(p => p.ChangedAt <= end.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(p => p.ProductId == productId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
}
