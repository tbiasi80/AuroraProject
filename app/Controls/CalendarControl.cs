using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

public sealed class CalendarControl : FrameworkElement
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Typeface Body = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface BodyBold = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface Display = new(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly string[] DayNames = { "LUN", "MAR", "MER", "GIO", "VEN", "SAB", "DOM" };

    private Project? _project;
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public CalendarControl()
    {
        ClipToBounds = true;
    }

    public DateTime Month
    {
        get => _month;
        set
        {
            _month = new DateTime(value.Year, value.Month, 1);
            InvalidateVisual();
        }
    }

    public void SetProject(Project project)
    {
        if (_project != null) _project.Changed -= OnProjectChanged;
        _project = project;
        _project.Changed += OnProjectChanged;
        InvalidateVisual();
    }

    private void OnProjectChanged() => Dispatcher.BeginInvoke(new Action(InvalidateVisual));

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (ActualWidth < 100 || ActualHeight < 100) return;

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var headerH = 28.0;
        var cellW = ActualWidth / 7;
        var cellH = (ActualHeight - headerH) / 6;

        // Weekday header
        for (var c = 0; c < 7; c++)
        {
            var ft = Text(DayNames[c], 9, c >= 5 ? ThemeColors.Brush("C5A6E8C") : ThemeColors.Brush("C7F95B3"), Display, pixelsPerDip);
            dc.DrawText(ft, new Point(c * cellW + (cellW - ft.Width) / 2, 7));
        }

        var firstOfMonth = _month;
        var offset = ((int)firstOfMonth.DayOfWeek + 6) % 7;
        var gridStart = firstOfMonth.AddDays(-offset);
        var today = DateTime.Today;

        var phaseByTask = BuildPhaseMap();

        for (var row = 0; row < 6; row++)
        {
            for (var col = 0; col < 7; col++)
            {
                var date = gridStart.AddDays(row * 7 + col);
                var x = col * cellW;
                var y = headerH + row * cellH;
                var rect = new Rect(x + 2, y + 2, cellW - 4, cellH - 4);
                var inMonth = date.Month == _month.Month && date.Year == _month.Year;

                if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(40, 5, 10, 19)), null, new Rect(x, y, cellW, cellH));

                if (date == today)
                {
                    var glow = new SolidColorBrush(Color.FromArgb(26, 34, 211, 238));
                    dc.DrawRoundedRectangle(glow, null, new Rect(x + 1, y + 1, cellW - 2, cellH - 2), 10, 10);
                    dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(170, 34, 211, 238)), 1.1), rect, 9, 9);
                }

                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(60, 20, 33, 54)), 1), new Point(x, y + cellH), new Point(x + cellW, y + cellH));
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(42, 20, 33, 54)), 1), new Point(x + cellW, y), new Point(x + cellW, y + cellH));

                var dayBrush = !inMonth
                    ? ThemeColors.Brush("C3D506A")
                    : date == today ? ThemeColors.Brush("C22D3EE") : ThemeColors.Brush("CAABBD4");
                var dayFt = Text(date.Day.ToString(CultureInfo.InvariantCulture), 10.5, dayBrush, date == today ? BodyBold : Body, pixelsPerDip);
                dc.DrawText(dayFt, new Point(x + 8, y + 6));

                if (_project == null || !inMonth) continue;

                var active = _project.Tasks
                    .Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0 && t.Start.Date <= date.Date && t.Finish.Date >= date.Date)
                    .OrderBy(t => t.Kind == TaskKind.Milestone ? 0 : 1)
                    .ThenBy(t => t.Start)
                    .ToList();

                if (active.Count == 0) continue;

                var chipY = y + 23;
                var maxChips = Math.Max(1, (int)((cellH - 28) / 17));
                var shown = 0;
                foreach (var task in active)
                {
                    if (shown >= maxChips - (active.Count > maxChips ? 1 : 0)) break;
                    var colorHex = phaseByTask.TryGetValue(task.Id, out var hex) ? hex : "#22D3EE";
                    var color = (Color)ColorConverter.ConvertFromString(colorHex);
                    if (task.Kind == TaskKind.Milestone)
                        color = (Color)ColorConverter.ConvertFromString("#A78BFA");

                    var chipRect = new Rect(x + 5, chipY, cellW - 10, 14);
                    var fill = new SolidColorBrush(Color.FromArgb(38, color.R, color.G, color.B));
                    dc.DrawRoundedRectangle(fill, null, chipRect, 4, 4);
                    dc.DrawRoundedRectangle(new SolidColorBrush(color), null, new Rect(x + 5, chipY + 2, 2.5, 10), 1.2, 1.2);
                    var label = task.Kind == TaskKind.Milestone ? "◆ " + task.Name : task.Name;
                    var ft = Text(label, 8.4, new SolidColorBrush(Color.FromArgb(225, 215, 230, 248)), Body, pixelsPerDip, cellW - 20);
                    dc.DrawText(ft, new Point(x + 11, chipY + 1));
                    chipY += 17;
                    shown++;
                }

                if (active.Count > shown)
                {
                    var ft = Text("+" + (active.Count - shown) + " altre", 8, ThemeColors.Brush("CAABDD2"), Body, pixelsPerDip);
                    dc.DrawText(ft, new Point(x + 8, chipY + 1));
                }
            }
        }
    }

    private Dictionary<int, string> BuildPhaseMap()
    {
        var result = new Dictionary<int, string>();
        if (_project == null) return result;

        var roots = _project.Tasks.Where(t => t.ParentId == 0).ToList();
        for (var i = 0; i < roots.Count; i++)
        {
            var color = Theme.ForIndex(i);
            void Walk(ProjectTask task)
            {
                result[task.Id] = color;
                foreach (var child in task.Children) Walk(child);
            }
            Walk(roots[i]);
        }
        return result;
    }

    private FormattedText Text(string text, double size, Brush brush, Typeface typeface, double pixelsPerDip, double maxWidth = 0)
    {
        var ft = new FormattedText(text, It, FlowDirection.LeftToRight, typeface, size, brush, pixelsPerDip);
        if (maxWidth > 0)
        {
            ft.MaxTextWidth = Math.Max(10, maxWidth);
            ft.Trimming = TextTrimming.CharacterEllipsis;
        }
        return ft;
    }

    private static Brush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}


