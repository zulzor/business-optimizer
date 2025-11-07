namespace BizOptimizer.Domain.Models;

public class Expense
{
    public int Id { get; set; }

    public DateTime Ts { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public decimal Qty { get; set; }

    public required string Unit { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Coef { get; set; }

    public decimal Total { get; set; }

    public required string Source { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int? RemoteId { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }
}
