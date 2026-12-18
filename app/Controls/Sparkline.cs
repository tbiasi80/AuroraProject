using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

/// <summary>Mini grafico a area/linea per i tile KPI.</summary>
public sealed class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IReadOnlyList<double>), typeof(Sparkline),
        new PropertyMetadata(null, OnChanged));

    public IReadOnlyList<double>? Values
    {
        get => (IReadOnlyList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((Sparkline)d).InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        var values = Values;
        if (values == null || values.Count < 2 || ActualWidth <= 0 || ActualHeight <= 0) return;

        var min = values.Min();
        var max = values.Max();
        var span = Math.Max(0.001, max - min);
        var pad = 3.0;
        var w = ActualWidth - pad * 2;
        var h = ActualHeight - pad * 2;

        Point PointAt(int i) => new(pad + i * w / (values.Count - 1),
            pad + h - (values[i] - min) / span * h);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(PointAt(0), true, true);
            for (var i = 1; i < values.Count; i++) ctx.LineTo(PointAt(i), true, false);
            ctx.LineTo(new Point(pad + w, pad + h), true, false);
            ctx.LineTo(new Point(pad, pad + h), true, false);
        }
        geometry.Freeze();
        dc.DrawGeometry(ThemeColors.Brush("SparkFillBrush"), null, geometry);

        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            ctx.BeginFigure(PointAt(0), false, false);
            for (var i = 1; i < values.Count; i++) ctx.LineTo(PointAt(i), true, false);
        }
        line.Freeze();
        dc.DrawGeometry(null, new Pen(ThemeColors.Brush("C22D3EE"), 1.5), line);
    }
}
