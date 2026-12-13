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

    private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(150, 169, 192));
    private static readonly Brush LunchBrush = new SolidColorBrush(Color.FromRgb(58, 48, 38));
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

        for (var i = 0; i < series.Count; i++)
        {
            var x = labelW + i * colW;
            var day = series[i];
            var hours = day.Hours.Length == slots.Length ? day.Hours : new double[slots.Length];
            for (var s = 0; s < slots.Length; s++)
            {
                var y = pad + s * rowH;
                dc.DrawRectangle(BrushFor(hours[s]), null, new Rect(x, y, Math.Max(1, colW - 1), rowH - 1));
            }
            if (day.IsOverload)
                dc.DrawRectangle(Brushes.OrangeRed, null, new Rect(x, pad - 5, Math.Max(1, colW - 1), 3));

            var label = day.Date.ToString("dd/MM", CultureInfo.GetCultureInfo("it-IT"));
            var formatted = new FormattedText(label, CultureInfo.GetCultureInfo("it-IT"), FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 8, LabelBrush, 1.0);
            dc.PushTransform(new RotateTransform(-90, x + colW / 2, pad + plotH + 4));
            dc.DrawText(formatted, new Point(-formatted.Width / 2, 0));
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

    private static Brush BrushFor(double value)
    {
        var key = (int)Math.Round(Math.Min(4, Math.Max(0, value)) * 10);
        if (BrushCache.TryGetValue(key, out var cached)) return cached;

        Color color;
        if (value <= 0.01) color = Color.FromRgb(19, 32, 43);
        else if (value <= 1.0)
        {
            var t = value;
            color = Color.FromRgb((byte)(24 + 10 * t), (byte)(60 + 151 * t), (byte)(78 + 160 * t));
        }
        else
        {
            var u = Math.Min(1, (value - 1) / 2);
            color = Color.FromRgb(251, (byte)(150 - 90 * u), (byte)(160 - 100 * u));
        }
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
