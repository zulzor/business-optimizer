namespace BizOptimizer.App.Models;

public sealed record ProductOption(int Id, string Name, string Unit, decimal Coef, decimal BasePrice)
{
    public override string ToString() => Name;
}
