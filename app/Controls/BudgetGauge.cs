using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

/// <summary>
/// Gauge a tre anelli: esterno = budget totale, medio = impegnato, interno = speso.
/// </summary>
public sealed class BudgetGauge : FrameworkElement
{
    public static readonly DependencyProperty SpentPercentProperty = DependencyProperty.Register(
        nameof(SpentPercent), typeof(double), typeof(BudgetGauge),
        new PropertyMetadata(0.0, OnChanged));
    public static readonly DependencyProperty CommittedPercentProperty = DependencyProperty.Register(
        nameof(CommittedPercent), typeof(double), typeof(BudgetGauge),
        new PropertyMetadata(0.0, OnChanged));
    public static readonly DependencyProperty PercentTextProperty = DependencyProperty.Register(
        nameof(PercentText), typeof(string), typeof(BudgetGauge),
        new PropertyMetadata("", OnChanged));


    public BudgetGauge()
    {
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(InvalidateVisual);
    }

    public double SpentPercent
    {
        get => (double)GetValue(SpentPercentProperty);
        set => SetValue(SpentPercentProperty, value);
    }

    public double CommittedPercent
    {
        get => (double)GetValue(CommittedPercentProperty);
        set => SetValue(CommittedPercentProperty, value);
    }

    public string PercentText
    {
        get => (string)GetValue(PercentTextProperty);
        set => SetValue(PercentTextProperty, value);
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((BudgetGauge)d).InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        var cx = ActualWidth / 2;
        var cy = ActualHeight / 2;
        var radius = Math.Max(8, Math.Min(cx, cy) - 8);
        if (radius <= 8) return;

        var track = ThemeColors.Brush("C1B2A42");
        var total = ThemeColors.Brush("CA78BFA");
        var committed = ThemeColors.Brush("CFBBF24");
        var accent = ThemeColors.Brush("C22D3EE");
        var over = ThemeColors.Brush("CFB7185");
        var text = ThemeColors.Brush("CEAF2FF");
        var muted = ThemeColors.Brush("CC2D5E8");
        var panel = ThemeColors.Brush("C0B1422");

        // Corpo esterno (stile neumorfico del tutorial CSS)
        dc.DrawEllipse(panel, new Pen(track, 1), new Point(cx, cy), radius + 3, radius + 3);
        DrawArc(dc, cx, cy, radius + 1, 100, track, 9);
        DrawArc(dc, cx, cy, radius, 100, total, 7);
        DrawArc(dc, cx, cy, radius - 8, CommittedPercent, committed, 6);
        DrawArc(dc, cx, cy, radius - 16, SpentPercent,
            SpentPercent > 100 ? over : accent, 6);

        // Disco interno incassato: luce in alto, ombra in basso
        var inner = radius - 27;
        if (inner > 8)
        {
            dc.DrawEllipse(panel, new Pen(track, 1), new Point(cx, cy), inner, inner);
            DrawArc(dc, cx, cy, inner, 35,
                ThemeColors.Brush("C20384A"), 2, -150);
            DrawArc(dc, cx, cy, inner, 35,
                ThemeColors.Brush("C0B1422"), 3, 25);
        }

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var ft = new FormattedText(PercentText, CultureInfo.GetCultureInfo("it-IT"),
            FlowDirection.LeftToRight, new Typeface("Bahnschrift, Segoe UI"),
            13, text, dpi);
        dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2 - 4));
        var cap = new FormattedText("SPESO / TOTALE", CultureInfo.GetCultureInfo("it-IT"),
            FlowDirection.LeftToRight, new Typeface("Segoe UI"),
            7, muted, dpi);
        dc.DrawText(cap, new Point(cx - cap.Width / 2, cy + 11));
    }

    private static void DrawArc(DrawingContext dc, double cx, double cy, double radius,
        double percent, Brush brush, double thickness, double startDegrees = -90)
    {
        var value = Math.Clamp(percent, 0.1, 100);
        var start = PointAt(cx, cy, radius, startDegrees);
        var end = PointAt(cx, cy, radius, startDegrees + 359.99 * value / 100);
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(radius, radius), 0, value > 50,
                SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        dc.DrawGeometry(null, new Pen(brush, thickness), geometry);
    }

    private static Point PointAt(double cx, double cy, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180.0;
        return new Point(cx + radius * Math.Cos(radians), cy + radius * Math.Sin(radians));
    }
}
