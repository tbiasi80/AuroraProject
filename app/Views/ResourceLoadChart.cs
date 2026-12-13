using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;

namespace AuroraPlan.Views;

/// <summary>
/// Istogramma giornaliero: barra grigia = capacità disponibile (70%),
/// azzurro = ore allocate, rosso = eccesso. Asse X = giorni, asse Y = ore.
/// </summary>
public class ResourceLoadChart : Control
{
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
        nameof(Series), typeof(IReadOnlyList<ResourceLoadDay>), typeof(ResourceLoadChart),
        new PropertyMetadata(null, OnSeriesChanged));

    private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(182, 199, 210));
    private static readonly Brush GridBrush = new SolidColorBrush(Color.FromRgb(48, 72, 88));
    private static readonly Brush CapacityBrush = new SolidColorBrush(Color.FromRgb(84, 97, 107));
    private static readonly Brush LoadBrush = new SolidColorBrush(Color.FromRgb(34, 211, 238));
    private static readonly Brush OverBrush = new SolidColorBrush(Color.FromRgb(251, 90, 105));
    private static readonly Pen GridPen = new Pen(GridBrush, 1);

    public IReadOnlyList<ResourceLoadDay>? Series
    {
        get => (IReadOnlyList<ResourceLoadDay>?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    private static void OnSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ResourceLoadChart)d).InvalidateVisual();

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Series?.Count ?? 0;
        var naturalWidth = 50 + count * 26 + 16;
        var width = double.IsInfinity(availableSize.Width) ? naturalWidth : Math.Max(availableSize.Width, naturalWidth);
        var height = double.IsInfinity(availableSize.Height) ? 300 : Math.Max(availableSize.Height, 300);
        return new Size(width, height);
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        var series = Series;
        if (series == null || series.Count == 0)
        {
            DrawText(dc, "Nessun dato di carico per questa risorsa", 12, 20, ActualHeight / 2, LabelBrush);
            return;
        }

        const double labelW = 42, pad = 10, labelH = 34;
        var plotW = Math.Max(1, ActualWidth - labelW - 16);
        var plotH = Math.Max(1, ActualHeight - labelH - pad * 2);
        var bottom = pad + plotH;

        var maxHours = series.Max(d => Math.Max(d.Capacity, d.Load));
        var step = maxHours <= 8 ? 2 : maxHours <= 16 ? 4 : maxHours <= 32 ? 8 : 16;
        var scaleMax = Math.Max(step, Math.Ceiling(maxHours / step) * step);

        for (var v = 0; v <= scaleMax; v += step)
        {
            var y = bottom - v / scaleMax * plotH;
            dc.DrawLine(GridPen, new Point(labelW, y), new Point(labelW + plotW, y));
            DrawText(dc, $"{v:0} h", 9, 4, y - 7, LabelBrush);
        }

        var colW = plotW / series.Count;
        var barW = Math.Max(2, Math.Min(colW - 4, 34));
        var it = CultureInfo.GetCultureInfo("it-IT");

        for (var i = 0; i < series.Count; i++)
        {
            var day = series[i];
            var x = labelW + i * colW + (colW - barW) / 2;
            var capH = Math.Min(plotH, day.Capacity / scaleMax * plotH);
            var loadH = Math.Min(plotH * 1.4, day.Load / scaleMax * plotH);

            dc.DrawRectangle(CapacityBrush, null, new Rect(x, bottom - capH, barW, capH));
            if (day.Load > 0)
            {
                var blueH = Math.Min(loadH, capH);
                if (blueH > 0) dc.DrawRectangle(LoadBrush, null, new Rect(x, bottom - blueH, barW, blueH));
                if (loadH > capH)
                    dc.DrawRectangle(OverBrush, null, new Rect(x, bottom - loadH, barW, loadH - capH));
            }

            var label = day.Date.Day == 1 ? day.Date.ToString("dd/MM", it) : day.Date.Day.ToString(it);
            var brush = day.IsOverload ? OverBrush : LabelBrush;
            DrawText(dc, label, 9, x + (barW - 14) / 2, bottom + 6, brush);
        }
    }

    private static void DrawText(DrawingContext dc, string text, double size, double x, double y, Brush brush)
    {
        var formatted = new FormattedText(text, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, brush, 1.0);
        dc.DrawText(formatted, new Point(x, y));
    }
}
