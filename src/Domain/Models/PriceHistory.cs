namespace BizOptimizer.Domain.Models;

public class PriceHistory
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public decimal OldPrice { get; set; }

    public decimal NewPrice { get; set; }

    public decimal OldCoef { get; set; }

    public decimal NewCoef { get; set; }

    public required string Source { get; set; }

    public DateTime ChangedAt { get; set; }
}
