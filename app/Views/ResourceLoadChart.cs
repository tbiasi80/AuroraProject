using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;

namespace AuroraPlan.Views;

/// <summary>Mappa giorno/ora: colonne = giorni, righe = fasce orarie, intensità = carico.</summary>
public class ResourceLoadChart : Control
{
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(
        nameof(Series), typeof(IReadOnlyList<ResourceLoadDay>), typeof(ResourceLoadChart),
        new PropertyMetadata(null, OnSeriesChanged));

    private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(182, 199, 210));
    private static readonly Brush LunchBrush = new SolidColorBrush(Color.FromRgb(58, 48, 38));
    private static readonly Brush CapacityBrush = new SolidColorBrush(Color.FromRgb(44, 75, 86));
    private static readonly Dictionary<int, Brush> BrushCache = new();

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
        var naturalWidth = 48 + count * 24 + 16;
        var width = double.IsInfinity(availableSize.Width)
            ? naturalWidth
            : Math.Max(availableSize.Width, naturalWidth);
        var height = double.IsInfinity(availableSize.Height)
            ? 330
            : Math.Max(availableSize.Height, 330);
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

        const double labelW = 44, pad = 10, labelH = 52;
        var plotW = Math.Max(1, ActualWidth - labelW - 16);
        var plotH = Math.Max(1, ActualHeight - labelH - pad * 2);
        var slots = Scheduler.HourSlots;
        var rowH = plotH / slots.Length;
        var colW = plotW / series.Count;
        var maxAlloc = series.Max(d => d.Hours.Length == slots.Length ? d.Hours.Max() : 0);
        var maxCap = series.Max(d => d.Capacity / slots.Length);
        var scale = Math.Max(1.0, Math.Max(maxAlloc, maxCap));

        for (var i = 0; i < series.Count; i++)
        {
            var x = labelW + i * colW;
            var day = series[i];
            var hours = day.Hours.Length == slots.Length ? day.Hours : new double[slots.Length];
            var capacityPerSlot = day.Capacity / slots.Length;
            for (var s = 0; s < slots.Length; s++)
            {
                var bottom = pad + (s + 1) * rowH;
                var mutedH = Math.Min(rowH, capacityPerSlot / scale * rowH);
                dc.DrawRectangle(CapacityBrush, null,
                    new Rect(x, bottom - mutedH, Math.Max(1, colW - 1), mutedH));

                var allocated = hours[s];
                if (allocated > 0.01)
                {
                    var vividH = Math.Min(rowH, allocated / scale * rowH);
                    dc.DrawRectangle(BrushFor(allocated, day.IsOverload), null,
                        new Rect(x, bottom - vividH, Math.Max(1, colW - 1), vividH));
                }
            }
            if (day.IsOverload)
                dc.DrawRectangle(Brushes.OrangeRed, null, new Rect(x, pad - 6, Math.Max(1, colW - 1), 4));

            var label = day.Date.ToString("dd/MM", CultureInfo.GetCultureInfo("it-IT"));
            var formatted = new FormattedText(label, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 9, day.IsOverload ? Brushes.OrangeRed : LabelBrush, 1.0);
            dc.PushTransform(new RotateTransform(-90, x + colW / 2, ActualHeight - 6));
            dc.DrawText(formatted, new Point(0, 0));
            dc.Pop();
        }

        for (var s = 0; s < slots.Length; s++)
            DrawText(dc, $"{slots[s]:00}:00", 9, 4, pad + s * rowH + rowH / 2 - 6, LabelBrush);

        var lunchIndex = Array.IndexOf(slots, Scheduler.LunchStartHour);
        if (lunchIndex < 0) lunchIndex = Array.FindIndex(slots, h => h >= Scheduler.LunchStartHour);
        if (lunchIndex >= 0)
        {
            var y = pad + lunchIndex * rowH;
            dc.DrawRectangle(LunchBrush, null, new Rect(labelW, y, plotW, rowH));
            DrawText(dc, "pausa pranzo 13:00–14:00", 8, labelW + 6, y + 2, LabelBrush);
        }
    }

    private static Brush BrushFor(double value, bool hot)
    {
        var key = (hot ? 1000 : 0) + (int)Math.Round(Math.Min(4, Math.Max(0, value)) * 10);
        if (BrushCache.TryGetValue(key, out var cached)) return cached;

        Color color;
        if (hot) color = Color.FromRgb(251, 90, 105);
        else if (value <= 1.0)
        {
            var t = value;
            color = Color.FromRgb((byte)(34 + 12 * t), (byte)(180 + 31 * t), (byte)(205 + 33 * t));
        }
        else color = Color.FromRgb(251, 150, 160);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        BrushCache[key] = brush;
        return brush;
    }

    private static void DrawText(DrawingContext dc, string text, double size, double x, double y, Brush brush)
    {
        var formatted = new FormattedText(text, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, brush, 1.0);
        dc.DrawText(formatted, new Point(x, y));
    }
}
