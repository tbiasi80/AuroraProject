using System.Globalization;
using System.Windows;
using System.Windows.Media;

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

    private static readonly Brush Track = new SolidColorBrush(Color.FromRgb(34, 54, 74));
    private static readonly Brush TotalBrush = new SolidColorBrush(Color.FromRgb(74, 100, 122));
    private static readonly Brush CommittedBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
    private static readonly Brush NormalBrush = new SolidColorBrush(Color.FromRgb(34, 211, 238));
    private static readonly Brush OverBrush = new SolidColorBrush(Color.FromRgb(251, 113, 133));
    private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(226, 236, 250));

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

        DrawArc(dc, cx, cy, radius, 100, Track, 5);
        DrawArc(dc, cx, cy, radius, 100, TotalBrush, 2.5);
        DrawArc(dc, cx, cy, radius - 7, CommittedPercent, CommittedBrush, 5);
        DrawArc(dc, cx, cy, radius - 14, SpentPercent,
            SpentPercent > 100 ? OverBrush : NormalBrush, 5);

        var ft = new FormattedText(PercentText, CultureInfo.GetCultureInfo("it-IT"),
            FlowDirection.LeftToRight, new Typeface("Bahnschrift, Segoe UI"),
            13, LabelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft, new Point(cx - ft.Width / 2, cy - ft.Height / 2));
    }

    private static void DrawArc(DrawingContext dc, double cx, double cy, double radius,
        double percent, Brush brush, double thickness)
    {
        var value = Math.Clamp(percent, 0.1, 100);
        var start = PointAt(cx, cy, radius, -90);
        var end = PointAt(cx, cy, radius, -90 + 359.99 * value / 100);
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
