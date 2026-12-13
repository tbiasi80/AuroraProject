using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;

namespace AuroraPlan.Views;

/// <summary>Grafico senza dipendenze: barre carico/giorno con linea di capacità.</summary>
public class ResourceLoadChart : Control
{
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
        nameof(Series), typeof(IReadOnlyList<ResourceLoadDay>), typeof(ResourceLoadChart),
        new PropertyMetadata(null, OnSeriesChanged));

    private static readonly Brush BarBrush = new SolidColorBrush(Color.FromRgb(34, 211, 238));
    private static readonly Brush OverBrush = new SolidColorBrush(Color.FromRgb(251, 113, 133));
    private static readonly Brush CapacityBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
    private static readonly Brush GridBrush = new SolidColorBrush(Color.FromRgb(48, 72, 88));
    private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(150, 169, 192));
    private static readonly Pen GridPen = new Pen(GridBrush, 1);
    private static readonly Pen CapacityPen;

    static ResourceLoadChart()
    {
        CapacityPen = new Pen(CapacityBrush, 1.5);
        CapacityPen.DashStyle = new DashStyle(new[] { 5.0, 4.0 }, 0);
    }

    public IReadOnlyList<ResourceLoadDay>? Series
    {
        get => (IReadOnlyList<ResourceLoadDay>?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    private static void OnSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ResourceLoadChart)d).InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        var series = Series;
        if (series == null || series.Count == 0)
        {
            DrawText(dc, "Nessun dato di carico per questa risorsa", 12, ActualWidth / 2 - 110, ActualHeight / 2, LabelBrush);
            return;
        }

        const double pad = 18;
        var plotW = Math.Max(1, ActualWidth - pad * 2 - 26);
        var plotH = Math.Max(1, ActualHeight - pad * 2 - 18);
        var maxRatio = Math.Min(3.0, Math.Max(1.25, series.Max(s => s.Ratio)));

        foreach (var ratio in new[] { 0.0, 0.5, 1.0, 1.5, 2.0 })
        {
            if (ratio > maxRatio) continue;
            var y = pad + plotH - ratio / maxRatio * plotH;
            dc.DrawLine(GridPen, new Point(pad, y), new Point(pad + plotW, y));
            DrawText(dc, ratio.ToString("0.0", CultureInfo.InvariantCulture), 8, pad - 24, y - 6, LabelBrush);
        }

        var capY = pad + plotH - 1.0 / maxRatio * plotH;
        dc.DrawLine(CapacityPen, new Point(pad, capY), new Point(pad + plotW, capY));
        DrawText(dc, "capacità", 8, pad + plotW - 42, capY - 12, CapacityBrush);

        var step = plotW / series.Count;
        var barW = Math.Max(1, step - 1.5);
        var labelEvery = Math.Max(1, series.Count / 8);
        for (var i = 0; i < series.Count; i++)
        {
            var point = series[i];
            var ratio = Math.Min(point.Ratio, maxRatio);
            var h = ratio / maxRatio * plotH;
            var x = pad + i * step + (step - barW) / 2;
            var y = pad + plotH - h;
            dc.DrawRectangle(point.IsOverload ? OverBrush : BarBrush, null, new Rect(x, y, barW, h));
            if (i % labelEvery == 0)
                DrawText(dc, point.Date.ToString("dd/MM", CultureInfo.GetCultureInfo("it-IT")),
                    8, x - 4, pad + plotH + 4, LabelBrush);
        }
    }

    private static void DrawText(DrawingContext dc, string text, double size, double x, double y, Brush brush)
    {
        var formatted = new FormattedText(text, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, brush, 1.0);
        dc.DrawText(formatted, new Point(x, y));
    }
}
