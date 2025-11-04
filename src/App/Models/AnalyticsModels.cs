using System;
using System.Windows.Media;

namespace BizOptimizer.App.Models;

public sealed class AnalyticsSlice
{
    public string Label { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public double Percentage { get; init; }
    public double StartAngle { get; init; }
    public double SweepAngle { get; init; }
    public Brush Brush { get; init; } = Brushes.SlateBlue;
}

public sealed class AnalyticsBar
{
    public string Label { get; init; } = string.Empty;
    public decimal Value { get; init; }
    public double Percentage { get; init; }
    public Brush Brush { get; init; } = Brushes.SlateBlue;
}

public sealed class TrendPoint
{
    public DateTime Date { get; init; }
    public decimal Value { get; init; }
}

public enum ChartMode
{
    Pie,
    Columns,
    Trend
}
