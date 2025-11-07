namespace BizOptimizer.Domain.Models;

public class Product
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Unit { get; set; }

    public decimal Coef { get; set; } = 1.0m;

    public decimal BasePrice { get; set; }

    public int? RemoteId { get; set; }

    public string? Supplier { get; set; }

    public string? Note { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    public ICollection<PriceHistory> PriceHistory { get; set; } = new List<PriceHistory>();
}
