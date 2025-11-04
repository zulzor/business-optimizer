using System.Windows;
using System.Windows.Controls;

namespace BizOptimizer.App.Behaviors;

public static class NavigationView
{
    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.RegisterAttached(
            "IsCompact",
            typeof(bool),
            typeof(NavigationView),
            new PropertyMetadata(false));

    public static bool GetIsCompact(DependencyObject obj) =>
        (bool)obj.GetValue(IsCompactProperty);

    public static void SetIsCompact(DependencyObject obj, bool value) =>
        obj.SetValue(IsCompactProperty, value);
}
