using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using BizOptimizer.App.Models;

namespace BizOptimizer.App.Converters;

public sealed class PieSliceGeometryConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not AnalyticsSlice slice)
        {
            return Geometry.Empty;
        }

        const double radius = 100d;
        const double center = radius;

        var startRadians = DegreeToRadians(slice.StartAngle - 90);
        var endRadians = DegreeToRadians(slice.StartAngle + slice.SweepAngle - 90);

        var startPoint = new Point(center + radius * Math.Cos(startRadians), center + radius * Math.Sin(startRadians));
        var endPoint = new Point(center + radius * Math.Cos(endRadians), center + radius * Math.Sin(endRadians));

        var largeArc = slice.SweepAngle > 180;

        var figure = new PathFigure
        {
            StartPoint = new Point(center, center),
            IsClosed = true,
            IsFilled = true
        };
        figure.Segments.Add(new LineSegment(startPoint, true));
        figure.Segments.Add(new ArcSegment(endPoint, new Size(radius, radius), slice.SweepAngle, largeArc, SweepDirection.Clockwise, true));

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();

    private static double DegreeToRadians(double angle) => Math.PI * angle / 180.0;
}

public sealed class PercentageToHeightConverter : IValueConverter
{
    public double MaxHeight { get; set; } = 220d;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double d)
        {
            return Math.Max(4d, d * MaxHeight);
        }

        if (value is decimal dec)
        {
            return Math.Max(4d, (double)dec * MaxHeight);
        }

        return 4d;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
