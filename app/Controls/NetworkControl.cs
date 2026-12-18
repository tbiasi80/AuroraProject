using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;

namespace AuroraPlan.Controls;

/// <summary>
/// Draws the task network (precedence diagram) laid out in columns by dependency depth.
/// </summary>
public sealed class NetworkControl : FrameworkElement
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Typeface Body = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface BodyBold = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface Display = new(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private const double NodeW = 248;
    private const double NodeH = 124;
    private const double GapX = 88;
    private const double GapY = 26;
    private const double Pad = 36;

    private sealed class Node
    {
        public ProjectTask Task = null!;
        public int Layer;
        public int Slot;
        public Rect Bounds;
    }

    private readonly List<Node> _nodes = new();
    private readonly List<(Node From, Node To)> _edges = new();
    private readonly Dictionary<int, Node> _byTask = new();
    private Project? _project;
    private int _hover = -1;

    public NetworkControl()
    {
        ClipToBounds = true;
        Cursor = System.Windows.Input.Cursors.Arrow;
    }

    public event EventHandler? SelectionChanged;
    public event EventHandler? TaskActivated;

    public int? SelectedTaskId { get; private set; }

    public void SetProject(Project project)
    {
        if (_project != null) _project.Changed -= OnProjectChanged;
        _project = project;
        _project.Changed += OnProjectChanged;
        if (SelectedTaskId.HasValue && project.FindTask(SelectedTaskId.Value) == null)
            SelectedTaskId = null;
        InvalidateMeasure();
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
        Dispatcher.BeginInvoke(new Action(() =>
        {
            InvalidateMeasure();
            InvalidateVisual();
        }));
    }

    private void BuildLayout()
    {
        _nodes.Clear();
        _edges.Clear();
        _byTask.Clear();
        if (_project == null) return;

        var leaves = _project.Tasks
            .Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0)
            .ToList();
        if (leaves.Count == 0) return;

        var ids = leaves.Select(t => t.Id).ToHashSet();
        var byId = leaves.ToDictionary(t => t.Id);
        var succ = leaves.ToDictionary(t => t.Id, _ => new List<ProjectTask>());
        var indegree = leaves.ToDictionary(t => t.Id, _ => 0);
        foreach (var task in leaves)
        {
            task.PredecessorIds = task.PredecessorIds.Where(ids.Contains).Distinct().ToList();
            foreach (var pred in task.PredecessorIds)
            {
                succ[pred].Add(task);
                indegree[task.Id]++;
            }
        }

        var layer = leaves.ToDictionary(t => t.Id, _ => 0);
        var queue = new Queue<ProjectTask>(leaves.Where(t => indegree[t.Id] == 0));
        var visited = new HashSet<int>();
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!visited.Add(current.Id)) continue;
            foreach (var next in succ[current.Id])
            {
                layer[next.Id] = Math.Max(layer[next.Id], layer[current.Id] + 1);
                if (--indegree[next.Id] == 0) queue.Enqueue(next);
            }
        }

        foreach (var task in leaves.Where(t => !visited.Contains(t.Id)))
        {
            var best = 0;
            foreach (var pred in task.PredecessorIds)
                if (visited.Contains(pred)) best = Math.Max(best, layer[pred] + 1);
            layer[task.Id] = best;
        }

        var groups = leaves
            .GroupBy(t => layer[t.Id])
            .OrderBy(g => g.Key)
            .Select(g => (Layer: g.Key, Tasks: g.OrderBy(t => t.Wbs).ToList()))
            .ToList();
        var maxSlots = groups.Count == 0 ? 1 : groups.Max(g => g.Tasks.Count);
        var maxLayer = groups.Count == 0 ? 0 : groups.Max(g => g.Layer);

        foreach (var group in groups)
        {
            for (var slot = 0; slot < group.Tasks.Count; slot++)
            {
                var task = group.Tasks[slot];
                var node = new Node
                {
                    Task = task,
                    Layer = group.Layer,
                    Slot = slot,
                    Bounds = new Rect(
                        Pad + group.Layer * (NodeW + GapX),
                        Pad + slot * (NodeH + GapY),
                        NodeW,
                        NodeH)
                };
                _nodes.Add(node);
                _byTask[task.Id] = node;
            }
        }

        foreach (var node in _nodes)
        {
            foreach (var predId in node.Task.PredecessorIds)
                if (_byTask.TryGetValue(predId, out var from))
                    _edges.Add((from, node));
        }

        DesiredWidth = Pad * 2 + (maxLayer + 1) * NodeW + maxLayer * GapX;
        DesiredHeight = Pad * 2 + Math.Max(1, maxSlots) * NodeH + Math.Max(0, maxSlots - 1) * GapY;
    }

    private double DesiredWidth { get; set; }
    private double DesiredHeight { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        BuildLayout();
        return new Size(DesiredWidth, DesiredHeight);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

        if (_nodes.Count == 0)
        {
            DrawEmpty(dc);
            return;
        }

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        // Dotted field.
        var dot = new SolidColorBrush(Color.FromArgb(22, 130, 170, 220));
        dot.Freeze();
        for (var x = 24.0; x < ActualWidth; x += 34)
            for (var y = 24.0; y < ActualHeight; y += 34)
                dc.DrawEllipse(dot, null, new Point(x, y), 1, 1);

        foreach (var (from, to) in _edges)
        {
            var start = new Point(from.Bounds.Right, from.Bounds.Top + from.Bounds.Height / 2);
            var end = new Point(to.Bounds.Left, to.Bounds.Top + to.Bounds.Height / 2);
            var critical = from.Task.IsCritical && to.Task.IsCritical;
            var pen = new Pen(
                new SolidColorBrush(critical
                    ? Color.FromArgb(170, 251, 113, 133)
                    : Color.FromArgb(120, 100, 135, 180)),
                critical ? 1.7 : 1.2);

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false, false);
                var mid = Math.Max(start.X + 24, end.X - 46);
                ctx.BezierTo(new Point(mid, start.Y), new Point(mid, end.Y), new Point(end.X - 7, end.Y), true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(null, pen, geometry);

            var arrow = new StreamGeometry();
            using (var ctx = arrow.Open())
            {
                ctx.BeginFigure(end, true, true);
                ctx.LineTo(new Point(end.X - 8, end.Y - 4), true, false);
                ctx.LineTo(new Point(end.X - 8, end.Y + 4), true, false);
            }
            arrow.Freeze();
            dc.DrawGeometry(pen.Brush, null, arrow);
        }

        for (var i = 0; i < _nodes.Count; i++)
            DrawNode(dc, _nodes[i], i == _hover, pixelsPerDip);
    }

    private void DrawNode(DrawingContext dc, Node node, bool hover, double pixelsPerDip)
    {
        var task = node.Task;
        var rect = node.Bounds;
        var selected = SelectedTaskId == task.Id;
        var accent = task.IsCritical
            ? Color.FromRgb(251, 113, 133)
            : task.IsDone
                ? Color.FromRgb(52, 211, 153)
                : task.Progress > 0
                    ? Color.FromRgb(34, 211, 238)
                    : Color.FromRgb(96, 125, 168);

        // Shadow and surface.
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), null,
            new Rect(rect.X + 2, rect.Y + 4, rect.Width, rect.Height), 13, 13);
        var fill = new LinearGradientBrush(
            Color.FromRgb(15, 28, 46),
            Color.FromRgb(9, 18, 30),
            new Point(0, 0), new Point(0.7, 1));
        fill.Freeze();
        dc.DrawRoundedRectangle(fill, new Pen(new SolidColorBrush(Color.FromArgb(
            (byte)(selected ? 255 : hover ? 200 : 120), accent.R, accent.G, accent.B)),
            selected ? 1.8 : 1.1), rect, 13, 13);

        // Accent spine.
        var spine = new SolidColorBrush(Color.FromArgb((byte)(selected ? 255 : 210), accent.R, accent.G, accent.B));
        spine.Freeze();
        dc.PushClip(new RectangleGeometry(rect, 13, 13));
        dc.DrawRectangle(spine, null, new Rect(rect.X, rect.Y, 3.4, rect.Height));
        dc.Pop();

        if (task.IsCritical && !task.IsDone)
        {
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(45, 251, 113, 133)), null,
                new Point(rect.Right - 16, rect.Top + 29), 9, 9);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(251, 113, 133)), null,
                new Point(rect.Right - 16, rect.Top + 29), 2.6, 2.6);
        }

        var wbs = Text(task.Wbs, 8.6, ThemeColors.Brush("C5F7694"), Display, pixelsPerDip);
        dc.DrawText(wbs, new Point(rect.X + 14, rect.Y + 8));

        var pct = Text($"{task.Progress:0}%", 8.6, ThemeColors.Brush("CC2D5E8"), Body, pixelsPerDip);
        dc.DrawText(pct, new Point(rect.Right - 14 - pct.Width - (task.IsCritical && !task.IsDone ? 12 : 0), rect.Y + 8));

        var name = Text(task.Name, 11.6, ThemeColors.Brush("CEAF2FF"), BodyBold, pixelsPerDip, rect.Width - 66);
        dc.DrawText(name, new Point(rect.X + 14, rect.Y + 21));

        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(38, 130, 165, 210)), 1);
        gridPen.Freeze();
        var lineY = rect.Y + 42;
        dc.DrawLine(gridPen, new Point(rect.X + 14, lineY), new Point(rect.Right - 14, lineY));

        // PERT timing cells: early start / duration / early finish on top,
        // late start / total float / late finish underneath.
        var colW = (rect.Width - 28) / 3;
        var x1 = rect.X + 14;
        var x2 = x1 + colW;
        var x3 = x2 + colW;
        var topLabelY = rect.Y + 47;
        var topValueY = rect.Y + 59;
        var bottomLabelY = rect.Y + 79;
        var bottomValueY = rect.Y + 90;

        for (var i = 1; i <= 2; i++)
        {
            var x = x1 + i * colW;
            dc.DrawLine(gridPen, new Point(x, rect.Y + 46), new Point(x, rect.Y + 106));
        }

        DrawCell(dc, "IP", x1, colW, topLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, "DURATA", x2, colW, topLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, "FP", x3, colW, topLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, task.Start.ToString("dd MMM", It), x1, colW, topValueY, "#DCE7F7", pixelsPerDip, 9.8, Body);
        DrawCell(dc, task.Kind == TaskKind.Milestone ? "Milestone" : $"{task.DisplayDuration} gg",
            x2, colW, topValueY, "#DCE7F7", pixelsPerDip, 9.8, Body);
        DrawCell(dc, task.Finish.ToString("dd MMM", It), x3, colW, topValueY, "#DCE7F7", pixelsPerDip, 9.8, Body);

        DrawCell(dc, "IT", x1, colW, bottomLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, "MARGINE", x2, colW, bottomLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, "FT", x3, colW, bottomLabelY, "#617A9A", pixelsPerDip, 7.6, Display);
        DrawCell(dc, task.LateStart.ToString("dd MMM", It), x1, colW, bottomValueY, "#A9BCD4", pixelsPerDip, 9.8, Body);
        DrawCell(dc, task.IsCritical ? "0 gg" : $"{task.SlackDays} gg", x2, colW, bottomValueY,
            task.IsCritical ? "#FB7185" : "#C2D5E8", pixelsPerDip, 9.8, BodyBold);
        DrawCell(dc, task.LateFinish.ToString("dd MMM", It), x3, colW, bottomValueY, "#A9BCD4", pixelsPerDip, 9.8, Body);

        var track = new Rect(rect.X + 14, rect.Bottom - 11, rect.Width - 28, 3.5);
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(90, 40, 60, 84)), null, track, 1.8, 1.8);
        var fillW = Math.Max(0, track.Width * Math.Clamp(task.Progress / 100.0, 0, 1));
        if (fillW > 0.5)
        {
            var progressBrush = new LinearGradientBrush(
                Color.FromArgb(255, accent.R, accent.G, accent.B),
                Color.FromArgb(210, (byte)Math.Min(255, accent.R + 30), (byte)Math.Min(255, accent.G + 20), 255),
                0);
            progressBrush.Freeze();
            dc.DrawRoundedRectangle(progressBrush, null, new Rect(track.X, track.Y, fillW, track.Height), 1.8, 1.8);
        }
    }

    private void DrawCell(DrawingContext dc, string text, double left, double width, double top,
        string color, double pixelsPerDip, double size, Typeface typeface)
    {
        var formatted = Text(text, size, Brush(color), typeface, pixelsPerDip, width - 4);
        dc.DrawText(formatted, new Point(left + (width - formatted.Width) / 2, top));
    }

    private void DrawEmpty(DrawingContext dc)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var title = Text("Nessun collegamento da disegnare", 16, ThemeColors.Brush("CC2D5E8"), Display, pixelsPerDip);
        var sub = Text("Aggiungi attività e predecessori per vedere il reticolo logico.", 12, ThemeColors.Brush("C8A9FB8"), Body, pixelsPerDip);
        var cx = Math.Max(260, ActualWidth / 2);
        var cy = Math.Max(160, ActualHeight / 2);
        dc.DrawText(title, new Point(cx - title.Width / 2, cy - 20));
        dc.DrawText(sub, new Point(cx - sub.Width / 2, cy + 8));
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = e.GetPosition(this);
        var index = _nodes.FindIndex(n => n.Bounds.Contains(point));
        if (index != _hover)
        {
            _hover = index;
            Cursor = index >= 0 ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != -1)
        {
            _hover = -1;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var point = e.GetPosition(this);
        var node = _nodes.FirstOrDefault(n => n.Bounds.Contains(point));
        if (node == null) return;
        SelectedTaskId = node.Task.Id;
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



