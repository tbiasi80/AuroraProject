using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

public sealed class GanttControl : FrameworkElement
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Typeface Body = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface BodyBold = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface Display = new(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private readonly List<ProjectTask> _rows = new();
    private readonly Dictionary<int, Brush> _phaseBrushes = new();
    private Project? _project;
    private int _hoverIndex = -1;

    public GanttControl()
    {
        ClipToBounds = true;
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(InvalidateVisual);
        Cursor = System.Windows.Input.Cursors.Arrow;
    }

    public static readonly DependencyProperty HoverTextProperty = DependencyProperty.Register(
        nameof(HoverText), typeof(string), typeof(GanttControl), new PropertyMetadata(""));

    public string HoverText
    {
        get => (string)GetValue(HoverTextProperty);
        set => SetValue(HoverTextProperty, value);
    }

    public event EventHandler? SelectionChanged;
    public event EventHandler? TaskActivated;

    public int? SelectedTaskId { get; private set; }

    public ProjectTask? SelectedTask => SelectedTaskId.HasValue
        ? _rows.FirstOrDefault(t => t.Id == SelectedTaskId.Value)
        : null;

    public void SetProject(Project project)
    {
        if (_project != null) _project.Changed -= OnProjectChanged;
        _project = project;
        _project.Changed += OnProjectChanged;
        if (SelectedTaskId.HasValue && project.FindTask(SelectedTaskId.Value) == null)
            SelectedTaskId = null;
        InvalidateVisual();
    }

    public void SelectTask(int? id)
    {
        SelectedTaskId = id;
        InvalidateVisual();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnProjectChanged()
    {
        Dispatcher.BeginInvoke(new Action(InvalidateVisual));
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

        if (ActualWidth < 200 || ActualHeight < 80) return;

        if (_project == null || _project.Tasks.Count == 0)
        {
            DrawEmpty(dc);
            return;
        }

        BuildRows();
        if (_rows.Count == 0)
        {
            DrawEmpty(dc);
            return;
        }

        var headerH = 54.0;
        var tableW = Math.Clamp(ActualWidth * 0.43, 430, 590);
        var rowH = Math.Clamp((ActualHeight - headerH - 4) / _rows.Count, 20, 36);
        var timeX = tableW + 10;
        var timeRight = ActualWidth - 16;
        var timeW = Math.Max(80, timeRight - timeX);

        var minDate = _project.Summary.Start.Date;
        var maxDate = _project.Summary.Finish.Date;
        if (maxDate < minDate) maxDate = minDate;
        var mondayOffset = ((int)minDate.DayOfWeek + 6) % 7;
        var timelineStart = minDate.AddDays(-mondayOffset);
        var lastOffset = ((int)maxDate.DayOfWeek + 6) % 7;
        var timelineEnd = maxDate.AddDays(6 - lastOffset).AddDays(7);
        var totalDays = Math.Max(7, (timelineEnd - timelineStart).Days);
        var dayW = timeW / totalDays;

        double XFor(DateTime date) => timeX + (date.Date - timelineStart).TotalDays * dayW;

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        // Header surface
        var headerBrush = new LinearGradientBrush(Color.FromRgb(11, 22, 38), Color.FromRgb(8, 16, 28), 0);
        dc.DrawRectangle(headerBrush, null, new Rect(0, 0, ActualWidth, headerH));
        dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(27, 42, 66)), 1), new Point(0, headerH - 0.5), new Point(ActualWidth, headerH - 0.5));

        // Weekends + week grid, body
        for (var i = 0; i < totalDays; i++)
        {
            var date = timelineStart.AddDays(i);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                var x = timeX + i * dayW;
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(46, 5, 10, 19)), null, new Rect(x, headerH, dayW + 0.5, ActualHeight - headerH));
            }

            var gridX = timeX + i * dayW;
            dc.DrawLine(new Pen(ThemeColors.Brush("C1A2A3D"), 0.5), new Point(gridX, headerH), new Point(gridX, ActualHeight));

            if (date.DayOfWeek == DayOfWeek.Monday)
            {
                var x = timeX + i * dayW;
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(38, 100, 140, 190)), 1), new Point(x, headerH), new Point(x, ActualHeight));
            }

            if (date.Day == 1)
            {
                var x = timeX + i * dayW;
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(80, 120, 170, 220)), 1), new Point(x, 0), new Point(x, ActualHeight));
            }
        }

        // Month labels and week numbers
        var monthGroups = new List<(DateTime Start, int Days)>();
        for (var i = 0; i < totalDays; i++)
        {
            var date = timelineStart.AddDays(i);
            if (monthGroups.Count == 0 || date.Month != monthGroups[^1].Start.Month || date.Year != monthGroups[^1].Start.Year)
                monthGroups.Add((date, 1));
            else
                monthGroups[^1] = (monthGroups[^1].Start, monthGroups[^1].Days + 1);
        }

        var monthIndex = 0;
        foreach (var group in monthGroups)
        {
            var x = timeX + monthGroups.Take(monthIndex).Sum(g => g.Days) * dayW;
            var w = group.Days * dayW;
            var label = group.Start.ToString("MMM yyyy", It).ToUpperInvariant().Replace(".", "");
            var ft = Text(label, 10.5, ThemeColors.Brush("C8FA6C6"), Display, pixelsPerDip);
            if (w > ft.Width + 10)
                dc.DrawText(ft, new Point(x + w / 2 - ft.Width / 2, 8));
            else if (w > 30)
                dc.DrawText(Text(group.Start.ToString("MMM", It).ToUpperInvariant().Replace(".", ""), 9.5, ThemeColors.Brush("C8FA6C6"), Display, pixelsPerDip), new Point(x + 4, 9));
            monthIndex++;
        }

        for (var i = 0; i < totalDays; i++)
        {
            var date = timelineStart.AddDays(i);
            var x = timeX + i * dayW;
            var weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var label = Text(date.Day.ToString("00"), Math.Clamp(dayW * 0.42, 6, 9.5),
                Brush(weekend ? "#7289A3" : "#D7E5F2"), Body, pixelsPerDip);
            dc.DrawText(label, new Point(x + (dayW - label.Width) / 2, 43));

            if (date.DayOfWeek == DayOfWeek.Monday)
            {
                var week = ISOWeek.GetWeekOfYear(date);
                var weekFt = Text("S" + week.ToString("00"), 8.5, ThemeColors.Brush("C7B93AE"), Body, pixelsPerDip);
                if (weekFt.Width < dayW * 7)
                    dc.DrawText(weekFt, new Point(x + 4, 32));
            }
        }

        // Table header
        var labelBrush = ThemeColors.Brush("CAABDD2");
        DrawHeaderLabel(dc, "WBS", 16, 19, pixelsPerDip, labelBrush);
        DrawHeaderLabel(dc, "ATTIVITÀ", 66, 19, pixelsPerDip, labelBrush);
        DrawHeaderLabel(dc, "RISORSE", tableW - 196, 19, pixelsPerDip, labelBrush);
        DrawHeaderLabelRight(dc, "DURATA", tableW - 114, 19, pixelsPerDip, labelBrush);
        DrawHeaderLabelRight(dc, "INIZIO", tableW - 62, 19, pixelsPerDip, labelBrush);

        var dividerPen = new Pen(new SolidColorBrush(Color.FromRgb(29, 46, 71)), 1);
        dc.DrawLine(dividerPen, new Point(tableW, 0), new Point(tableW, ActualHeight));

        // Today line
        var today = DateTime.Today;
        var todayInside = today >= timelineStart && today <= timelineEnd;
        var todayX = XFor(today);

        // Rows
        for (var i = 0; i < _rows.Count; i++)
        {
            var task = _rows[i];
            var y = headerH + i * rowH;
            if (y > ActualHeight) break;

            var selected = SelectedTaskId == task.Id;
            if (selected)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(255, 16, 38, 58)), null, new Rect(0, y, ActualWidth, rowH));
                dc.DrawRectangle(ThemeColors.Brush("C22D3EE"), null, new Rect(0, y + 3, 3, rowH - 6));
            }
            else if (i == _hoverIndex)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(24, 120, 170, 220)), null, new Rect(0, y, ActualWidth, rowH));
            }
            else if (i % 2 == 0)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(14, 160, 200, 255)), null, new Rect(0, y, ActualWidth, rowH));
            }

            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(40, 44, 66, 94)), 1), new Point(0, y + rowH - 0.5), new Point(ActualWidth, y + rowH - 0.5));

            DrawTaskRow(dc, task, y, rowH, tableW, pixelsPerDip);
        }

        DrawDependencies(dc, headerH, rowH, XFor, pixelsPerDip);

        // Consegne degli ordini sulle righe delle attività collegate
        if (_project != null)
        {
            foreach (var order in _project.Orders)
            {
                foreach (var taskId in order.TaskIds)
                {
                    var row = _rows.FindIndex(t => t.Id == taskId);
                    if (row < 0) continue;
                    var task = _rows[row];
                    var x = XFor(order.ReadyDate);
                    var late = order.ReadyDate.Date > task.Start.Date;
                    var brush = Brush(late ? "#FB7185" : "#34D399");
                    var pen = new Pen(brush, 2);
                    var top = headerH + row * rowH;
                    dc.DrawLine(pen, new Point(x, top + 3), new Point(x, top + rowH - 3));
                    var tip = new StreamGeometry();
                    using (var ctx = tip.Open())
                    {
                        ctx.BeginFigure(new Point(x - 4, top + 2), true, true);
                        ctx.LineTo(new Point(x + 4, top + 2), true, false);
                        ctx.LineTo(new Point(x, top + 8), true, false);
                    }
                    tip.Freeze();
                    dc.DrawGeometry(brush, null, tip);
                }
            }
        }

        if (todayInside)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(150, 34, 211, 238)), 1.2)
            {
                DashStyle = new DashStyle(new double[] { 4, 4 }, 0)
            };
            dc.DrawLine(pen, new Point(todayX, 30), new Point(todayX, ActualHeight));
            var pillRect = new Rect(todayX - 21, 6, 42, 17);
            dc.DrawRoundedRectangle(ThemeColors.Brush("C22D3EE"), null, pillRect, 8.5, 8.5);
            var ft = Text("OGGI", 8.5, ThemeColors.Brush("C041018"), Display, pixelsPerDip);
            dc.DrawText(ft, new Point(todayX - ft.Width / 2, 8));
        }

        // Tooltip disegnato direttamente: WBS, nome e intervallo di date.
        if (_hoverIndex >= 0 && _hoverIndex < _rows.Count)
        {
            var task = _rows[_hoverIndex];
            var f1 = Text($"{task.Wbs}  {task.Name}", 10, ThemeColors.Brush("CEAF2FF"), Body, pixelsPerDip);
            var f2 = Text($"{task.Start:dd/MM/yyyy} - {task.Finish:dd/MM/yyyy}", 10,
                ThemeColors.Brush("CC2D5E8"), Body, pixelsPerDip);
            var w = Math.Max(f1.Width, f2.Width) + 22;
            const double h = 44;
            var tx = Math.Max(4, Math.Min(_hoverPoint.X + 16, ActualWidth - w - 4));
            var ty = Math.Max(4, Math.Min(_hoverPoint.Y + 16, ActualHeight - h - 4));
            var rect = new Rect(tx, ty, w, h);
            dc.DrawRoundedRectangle(ThemeColors.Brush("C0B1422"), null, rect, 6, 6);
            dc.DrawRoundedRectangle(null, new Pen(ThemeColors.Brush("C20384A"), 1), rect, 6, 6);
            dc.DrawText(f1, new Point(tx + 11, ty + 6));
            dc.DrawText(f2, new Point(tx + 11, ty + 23));
        }

        // Clip bottom line
        dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(20, 33, 54)), 1), new Point(0, Math.Min(ActualHeight - 0.5, headerH + _rows.Count * rowH)), new Point(ActualWidth, Math.Min(ActualHeight - 0.5, headerH + _rows.Count * rowH)));
    }

    private void BuildRows()
    {
        _rows.Clear();
        _phaseBrushes.Clear();
        if (_project == null) return;
        var visited = new HashSet<int>();
        var index = 0;

        void Walk(ProjectTask task, Brush phaseBrush)
        {
            if (!visited.Add(task.Id)) return;
            if (task.Level == 0)
            {
                phaseBrush = Brush(Theme.ForIndex(index));
                index++;
            }

            _rows.Add(task);
            _phaseBrushes[task.Id] = phaseBrush;
            foreach (var child in task.Children) Walk(child, phaseBrush);
        }

        foreach (var root in _project.Tasks.Where(t => t.ParentId == 0 || _project.FindTask(t.ParentId) == null))
            Walk(root, ThemeColors.Brush("C22D3EE"));

        foreach (var leftover in _project.Tasks.Where(t => !visited.Contains(t.Id)))
            Walk(leftover, ThemeColors.Brush("C869AB4"));
    }

    private void DrawTaskRow(DrawingContext dc, ProjectTask task, double y, double rowH, double tableW, double pixelsPerDip)
    {
        var centerY = y + rowH / 2;
        var indent = 16 + task.Level * 15;
        var phase = _phaseBrushes.TryGetValue(task.Id, out var brush) ? brush : ThemeColors.Brush("C22D3EE");
        var isSummary = task.Kind == TaskKind.Summary || task.Children.Count > 0;
        var isMilestone = task.Kind == TaskKind.Milestone;

        var wbsFt = Text(task.Wbs, 10, ThemeColors.Brush("C8FA4BC"), Body, pixelsPerDip);
        dc.DrawText(wbsFt, new Point(16, centerY - wbsFt.Height / 2));

        if (isSummary)
        {
            var chevron = new StreamGeometry();
            using (var ctx = chevron.Open())
            {
                ctx.BeginFigure(new Point(indent + 1, centerY - 3), true, true);
                ctx.LineTo(new Point(indent + 9, centerY - 3), true, false);
                ctx.LineTo(new Point(indent + 5, centerY + 3), true, false);
            }
            chevron.Freeze();
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(180, 147, 166, 196)), null, chevron);
            indent += 14;
        }
        else if (isMilestone)
        {
            var diamond = new StreamGeometry();
            using (var ctx = diamond.Open())
            {
                ctx.BeginFigure(new Point(indent + 4, centerY - 5), true, true);
                ctx.LineTo(new Point(indent + 9, centerY), true, false);
                ctx.LineTo(new Point(indent + 4, centerY + 5), true, false);
                ctx.LineTo(new Point(indent - 1, centerY), true, false);
            }
            diamond.Freeze();
            dc.DrawGeometry(ThemeColors.Brush("CA78BFA"), null, diamond);
            indent += 14;
        }
        else
        {
            dc.DrawEllipse(phase, null, new Point(indent + 4, centerY), 2.4, 2.4);
            indent += 13;
        }

        var resourceText = string.Join(", ", task.ResourceIds
            .Select(id => _project?.FindResource(id))
            .Where(r => r != null)
            .Select(r => r!.Initials));
        if (!string.IsNullOrWhiteSpace(resourceText))
        {
            var rft = Text(resourceText, 9.5, ThemeColors.Brush("C9FB3C8"), Body, pixelsPerDip, 62);
            dc.DrawText(rft, new Point(tableW - 196, centerY - rft.Height / 2));
        }

        if (task.HasResourceOverload)
        {
            var alert = new StreamGeometry();
            using (var ctx = alert.Open())
            {
                ctx.BeginFigure(new Point(indent - 10, centerY - 6), true, true);
                ctx.LineTo(new Point(indent - 19, centerY + 6), true, false);
                ctx.LineTo(new Point(indent - 1, centerY + 6), true, false);
            }
            alert.Freeze();
            dc.DrawGeometry(ThemeColors.Brush("CFB7185"), null, alert);
            indent += 14;
        }
        else if (task.IsOverdue || task.IsDueSoon)
        {
            var due = new StreamGeometry();
            using (var ctx = due.Open())
            {
                ctx.BeginFigure(new Point(indent - 10, centerY - 6), true, true);
                ctx.LineTo(new Point(indent - 19, centerY + 6), true, false);
                ctx.LineTo(new Point(indent - 1, centerY + 6), true, false);
            }
            due.Freeze();
            dc.DrawGeometry(ThemeColors.Brush("CFBBF24"), null, due);
            indent += 14;
        }

        var nameBrush = isSummary ? ThemeColors.Brush("CEAF2FF") : task.IsDone ? ThemeColors.Brush("CC9D6EA") : ThemeColors.Brush("CDCE7F7");
        var name = task.Name;
        var nameMax = tableW - indent - 215;
        var ft = Text(name, isSummary ? 12.0 : 11.6, nameBrush, isSummary ? BodyBold : Body, pixelsPerDip, nameMax);
        dc.DrawText(ft, new Point(indent, centerY - ft.Height / 2));

        var durationText = isMilestone ? "◆" : task.DisplayDuration + " gg";
        var durFt = Text(durationText, 10, ThemeColors.Brush("C7F95B3"), Body, pixelsPerDip);
        dc.DrawText(durFt, new Point(tableW - 114 - durFt.Width, centerY - durFt.Height / 2));

        var startFt = Text(task.Start.ToString("dd MMM", It), 10, ThemeColors.Brush("CC2D5E8"), Body, pixelsPerDip);
        dc.DrawText(startFt, new Point(tableW - 62 - startFt.Width, centerY - startFt.Height / 2));

        // Bars
        var xStart = TimeX(task.Start);
        var xFinish = TimeX(task.Finish);
        var width = Math.Max(8, xFinish - xStart + Math.Max(6, 8));
        var barH = isSummary ? 7.0 : 10.0;
        var barY = centerY - barH / 2;

        if (isMilestone)
        {
            var mx = xStart + 4;
            var size = 7.0;
            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(new Point(mx, centerY - size), true, true);
                ctx.LineTo(new Point(mx + size, centerY), true, false);
                ctx.LineTo(new Point(mx, centerY + size), true, false);
                ctx.LineTo(new Point(mx - size, centerY), true, false);
            }
            geom.Freeze();
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(28, 167, 139, 250)), null, new Point(mx, centerY), 12, 12);
            dc.DrawGeometry(ThemeColors.Brush("CA78BFA"), new Pen(ThemeColors.Brush("CDDD0FF"), 1), geom);
            return;
        }

        if (isSummary)
        {
            var summaryBrush = new SolidColorBrush(Color.FromArgb(230, 120, 145, 180));
            summaryBrush.Freeze();
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(40, 167, 139, 250)), new Pen(summaryBrush, 1), new Rect(xStart + 2, barY, width, barH), 2, 2);
            var cap = 5.0;
            var left = new StreamGeometry();
            using (var ctx = left.Open())
            {
                ctx.BeginFigure(new Point(xStart + 2, barY + barH), true, true);
                ctx.LineTo(new Point(xStart + 2 + cap, barY + barH), true, false);
                ctx.LineTo(new Point(xStart + 2, barY + barH + cap), true, false);
            }
            var right = new StreamGeometry();
            using (var ctx = right.Open())
            {
                ctx.BeginFigure(new Point(xStart + 2 + width, barY + barH), true, true);
                ctx.LineTo(new Point(xStart + 2 + width - cap, barY + barH), true, false);
                ctx.LineTo(new Point(xStart + 2 + width, barY + barH + cap), true, false);
            }
            left.Freeze();
            right.Freeze();
            dc.DrawGeometry(summaryBrush, null, left);
            dc.DrawGeometry(summaryBrush, null, right);
            return;
        }

        var fullRect = new Rect(xStart + 2, barY, width, barH);
        Brush accent;
        if (task.IsCritical) accent = ThemeColors.Brush("CFB7185");
        else if (task.IsDone) accent = ThemeColors.Brush("C34D399");
        else if (task.Progress > 0) accent = phase;
        else accent = ThemeColors.Brush("C869AB4");

        var baseColor = ((SolidColorBrush)accent).Color;
        var baseFill = new SolidColorBrush(Color.FromArgb(44, baseColor.R, baseColor.G, baseColor.B));
        baseFill.Freeze();
        var borderPen = new Pen(new SolidColorBrush(Color.FromArgb(190, baseColor.R, baseColor.G, baseColor.B)), 1);
        dc.DrawRoundedRectangle(baseFill, borderPen, fullRect, barH / 2, barH / 2);

        var progressW = width * Math.Clamp(task.Progress / 100.0, 0, 1);
        if (progressW > 1)
        {
            dc.PushClip(new RectangleGeometry(fullRect, barH / 2, barH / 2));
            var brightness = task.IsDone ? 1.0 : task.IsCritical ? 0.92 : 1.0;
            var grad = new LinearGradientBrush(
                Color.FromArgb(255, (byte)Math.Min(255, baseColor.R * brightness + 20), (byte)Math.Min(255, baseColor.G * brightness + 20), (byte)Math.Min(255, baseColor.B * brightness + 20)),
                Color.FromArgb(235, (byte)(baseColor.R * 0.75), (byte)(baseColor.G * 0.85), (byte)(baseColor.B * 1.0)),
                0);
            dc.DrawRectangle(grad, null, new Rect(xStart + 2, barY, progressW, barH));
            dc.Pop();
        }

        if (task.IsCritical && !task.IsDone)
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(50, 251, 113, 133)), null, new Point(xStart + 2 + width + 8, centerY), 7, 7);
        if (task.IsCritical && !task.IsDone)
            dc.DrawEllipse(ThemeColors.Brush("CFB7185"), null, new Point(xStart + 2 + width + 8, centerY), 2.3, 2.3);

        var pct = Text($"{task.Progress:0}%", 8.6, ThemeColors.Brush("C8FA6C6"), Body, pixelsPerDip);
        if (width + 40 < TimeWidth - (xStart - TimeX(DateTime.Today)) && width < 160)
            dc.DrawText(pct, new Point(xStart + width + 12, centerY - pct.Height / 2));

        if (task.HasBaseline)
        {
            var bx = TimeX(task.BaselineStart!.Value);
            var bw = Math.Max(5, TimeX(task.BaselineFinish!.Value) - bx + 6);
            var baselineY = barY + barH + 2.5;
            var baselineBrush = new SolidColorBrush(Color.FromArgb(150, 251, 191, 36));
            baselineBrush.Freeze();
            dc.DrawRoundedRectangle(baselineBrush, null, new Rect(bx + 2, baselineY, bw, 2.2), 1.1, 1.1);
            dc.DrawRectangle(baselineBrush, null, new Rect(bx + 2, baselineY - 1.4, 1.4, 5));
            dc.DrawRectangle(baselineBrush, null, new Rect(bx + 2 + bw - 1.4, baselineY - 1.4, 1.4, 5));
        }

        if (SelectedTaskId == task.Id)
        {
            var outline = new Rect(xStart, barY - 3, width + 5, barH + 6);
            dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(200, 34, 211, 238)), 1.2), outline, 7, 7);
        }
    }

    private Point _hoverPoint;

    private void DrawDependencies(DrawingContext dc, double headerH, double rowH, Func<DateTime, double> xFor, double pixelsPerDip)
    {
        if (_project == null) return;
        var rowIndex = _rows.Select((t, i) => (t, i)).ToDictionary(x => x.t.Id, x => x.i);
        var pen = new Pen(new SolidColorBrush(Color.FromArgb(110, 86, 116, 156)), 1.1);

        foreach (var task in _rows)
        {
            if (!rowIndex.TryGetValue(task.Id, out var toRow)) continue;
            var toY = headerH + toRow * rowH + rowH / 2;
            foreach (var predId in task.PredecessorIds)
            {
                if (!rowIndex.TryGetValue(predId, out var fromRow)) continue;
                var pred = _rows.FirstOrDefault(t => t.Id == predId);
                if (pred == null) continue;
                var fromX = xFor(pred.Finish) + 8;
                var fromY = headerH + fromRow * rowH + rowH / 2;
                var toX = xFor(task.Start) + 1;
                if (toX < fromX + 12) toX = fromX + 18;

                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    ctx.BeginFigure(new Point(fromX, fromY), false, false);
                    var midX = Math.Min(fromX + 10, toX - 6);
                    ctx.LineTo(new Point(midX, fromY), true, false);
                    ctx.LineTo(new Point(midX, toY), true, false);
                    ctx.LineTo(new Point(toX - 4, toY), true, false);
                }
                geometry.Freeze();
                dc.DrawGeometry(null, pen, geometry);

                var arrow = new StreamGeometry();
                using (var ctx = arrow.Open())
                {
                    ctx.BeginFigure(new Point(toX, toY), true, true);
                    ctx.LineTo(new Point(toX - 5, toY - 3.2), true, false);
                    ctx.LineTo(new Point(toX - 5, toY + 3.2), true, false);
                }
                arrow.Freeze();
                dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(170, 110, 145, 188)), null, arrow);
            }
        }
    }

    private void DrawHeaderLabel(DrawingContext dc, string text, double x, double y, double pixelsPerDip, Brush brush)
    {
        var ft = Text(text, 8.8, brush, Display, pixelsPerDip);
        dc.DrawText(ft, new Point(x, y));
    }

    private void DrawHeaderLabelRight(DrawingContext dc, string text, double x, double y, double pixelsPerDip, Brush brush)
    {
        var ft = Text(text, 8.8, brush, Display, pixelsPerDip);
        dc.DrawText(ft, new Point(x - ft.Width, y));
    }

    private void DrawEmpty(DrawingContext dc)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var ft = Text("Nessuna attività nel piano", 16, ThemeColors.Brush("CC2D5E8"), Display, pixelsPerDip);
        var sub = Text("Aggiungi la prima attività per vedere il diagramma di Gantt.", 12, ThemeColors.Brush("C8A9FB8"), Body, pixelsPerDip);
        dc.DrawText(ft, new Point(ActualWidth / 2 - ft.Width / 2, ActualHeight / 2 - 20));
        dc.DrawText(sub, new Point(ActualWidth / 2 - sub.Width / 2, ActualHeight / 2 + 8));
    }

    private double TimeX(DateTime date)
    {
        if (_project == null) return 0;
        var minDate = _project.Summary.Start.Date;
        var maxDate = _project.Summary.Finish.Date;
        if (maxDate < minDate) maxDate = minDate;
        var timelineStart = minDate.AddDays(-(((int)minDate.DayOfWeek + 6) % 7));
        var lastOffset = ((int)maxDate.DayOfWeek + 6) % 7;
        var timelineEnd = maxDate.AddDays(6 - lastOffset).AddDays(7);
        var tableW = Math.Clamp(ActualWidth * 0.43, 430, 590);
        var timeX = tableW + 10;
        var timeRight = ActualWidth - 16;
        var totalDays = Math.Max(7, (timelineEnd - timelineStart).Days);
        var dayW = Math.Max(1, (timeRight - timeX) / totalDays);
        return timeX + (date.Date - timelineStart).TotalDays * dayW;
    }

    private double TimeWidth => Math.Max(80, ActualWidth - Math.Clamp(ActualWidth * 0.43, 430, 590) - 26);

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var headerH = 54.0;
        var rowH = _rows.Count == 0 ? 0 : Math.Clamp((ActualHeight - headerH - 4) / _rows.Count, 20, 36);
        var index = rowH <= 0 ? -1 : (int)((e.GetPosition(this).Y - headerH) / rowH);
        if (index < 0 || index >= _rows.Count) index = -1;
        _hoverPoint = e.GetPosition(this);
        if (index >= 0)
        {
            var task = _rows[index];
            HoverText = $"{task.Wbs}  {task.Name}   |   {task.Start:dd/MM/yyyy} - {task.Finish:dd/MM/yyyy}";
        }
        else HoverText = "";
        InvalidateVisual();
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Cursor = index >= 0 ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            HoverText = "";
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var headerH = 54.0;
        var rowH = _rows.Count == 0 ? 0 : Math.Clamp((ActualHeight - headerH - 4) / _rows.Count, 20, 36);
        if (rowH <= 0) return;
        var index = (int)((e.GetPosition(this).Y - headerH) / rowH);
        if (index < 0 || index >= _rows.Count) return;

        var task = _rows[index];
        SelectedTaskId = task.Id;
        InvalidateVisual();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        if (e.ClickCount == 2) TaskActivated?.Invoke(this, EventArgs.Empty);
        else Focus();
    }

    private FormattedText Text(string text, double size, Brush brush, Typeface typeface, double pixelsPerDip, double maxWidth = 0)
    {
        var ft = new FormattedText(
            text,
            It,
            FlowDirection.LeftToRight,
            typeface,
            size,
            brush,
            pixelsPerDip);
        if (maxWidth > 0)
        {
            ft.MaxTextWidth = Math.Max(20, maxWidth);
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




