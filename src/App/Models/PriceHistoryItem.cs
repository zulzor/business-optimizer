using BizOptimizer.Domain.Models;

namespace BizOptimizer.App.Models;

public sealed class PriceHistoryItem
{
    public PriceHistoryItem(PriceHistory entry)
    {
        Id = entry.Id;
        ProductId = entry.ProductId;
        ProductName = entry.Product?.Name ?? string.Empty;
        OldPrice = entry.OldPrice;
        NewPrice = entry.NewPrice;
        Source = entry.Source;
        ChangedAt = entry.ChangedAt;
    }

    public int Id { get; }

    public int ProductId { get; }

    public string ProductName { get; }

    public decimal OldPrice { get; }

    public decimal NewPrice { get; }

    public string Source { get; }

    public DateTime ChangedAt { get; }
}
