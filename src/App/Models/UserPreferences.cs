namespace BizOptimizer.App.Models;

public sealed class UserPreferences
{
    public double NavigationWidth { get; set; } = 280d;

    public bool IsMenuCollapsed { get; set; }
}
