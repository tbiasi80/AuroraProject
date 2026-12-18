using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

/// <summary>Gauge radiale stile dashboard industriale: anello, tacche e valore centrale.</summary>
public sealed class RadialGauge : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(RadialGauge), new PropertyMetadata(0.0, OnChanged));
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(RadialGauge), new PropertyMetadata("", OnChanged));
    public static readonly DependencyProperty SubLabelProperty = DependencyProperty.Register(
        nameof(SubLabel), typeof(string), typeof(RadialGauge), new PropertyMetadata("", OnChanged));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string SubLabel { get => (string)GetValue(SubLabelProperty); set => SetValue(SubLabelProperty, value); }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((RadialGauge)d).InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        var cx = ActualWidth / 2;
        var cy = ActualHeight / 2;
        var r = Math.Max(10, Math.Min(cx, cy) - 12);
        if (r <= 10) return;

        var track = ThemeColors.Brush("C1B2A42");
        var accent = ThemeColors.Brush("C22D3EE");
        var text = ThemeColors.Brush("CEAF2FF");
        var muted = ThemeColors.Brush("CC2D5E8");
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        dc.DrawGeometry(null, new Pen(track, 11), Arc(r, 100, -90));
        dc.DrawGeometry(null, new Pen(accent, 11), Arc(r, Math.Clamp(Value, 0.1, 100), -90));
        dc.DrawGeometry(null, new Pen(ThemeColors.Brush("C20384A"), 1), Arc(r + 9, 100, -90));

        for (var i = 0; i <= 40; i++)
        {
            var a = -90 + i * 9;
            var inner = PointAt(cx, cy, r + 12, a);
            var outer = PointAt(cx, cy, r + (i % 5 == 0 ? 19 : 15), a);
            dc.DrawLine(new Pen(muted, i % 5 == 0 ? 1.2 : 0.7), inner, outer);
        }

        var v = new FormattedText(Label, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
            new Typeface("Bahnschrift, Segoe UI"), 26, text, dpi);
        dc.DrawText(v, new Point(cx - v.Width / 2, cy - v.Height / 2 - 8));
        var s = new FormattedText(SubLabel, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 9, muted, dpi);
        dc.DrawText(s, new Point(cx - s.Width / 2, cy + 14));
    }

    private StreamGeometry Arc(double radius, double percent, double start)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(PointAt(ActualWidth / 2, ActualHeight / 2, radius, start), false, false);
            ctx.ArcTo(PointAt(ActualWidth / 2, ActualHeight / 2, radius,
                    start + 359.99 * percent / 100), new Size(radius, radius), 0,
                percent > 50, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    private static Point PointAt(double cx, double cy, double r, double degrees)
    {
        var a = degrees * Math.PI / 180.0;
        return new Point(cx + r * Math.Cos(a), cy + r * Math.Sin(a));
    }
}
