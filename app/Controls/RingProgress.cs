using System.Windows;
using System.Windows.Media;

namespace AuroraPlan.Controls;

public sealed class RingProgress : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(RingProgress),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        nameof(Accent), typeof(Brush), typeof(RingProgress),
        new FrameworkPropertyMetadata(Brushes.Cyan, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush Accent
    {
        get => (Brush)GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size < 20) return;

        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var thickness = Math.Max(7, size * 0.085);
        var radius = (size - thickness) / 2 - 4;
        var value = Math.Clamp(Value, 0, 100);

        // Outer faint rings
        var track = new Pen(new SolidColorBrush(Color.FromArgb(255, 19, 31, 50)), thickness);
        dc.DrawEllipse(null, track, center, radius, radius);

        var innerTrack = new Pen(new SolidColorBrush(Color.FromArgb(90, 34, 211, 238)), 1);
        dc.DrawEllipse(null, innerTrack, center, radius - thickness - 7, radius - thickness - 7);

        var ticks = new Pen(new SolidColorBrush(Color.FromArgb(60, 100, 140, 190)), 1);
        for (var i = 0; i < 40; i++)
        {
            var angle = i * Math.PI * 2 / 40 - Math.PI / 2;
            var r1 = radius - thickness - 12;
            var r2 = r1 - (i % 5 == 0 ? 7 : 3);
            dc.DrawLine(ticks,
                new Point(center.X + Math.Cos(angle) * r1, center.Y + Math.Sin(angle) * r1),
                new Point(center.X + Math.Cos(angle) * r2, center.Y + Math.Sin(angle) * r2));
        }

        if (value <= 0.5) return;

        var endAngle = -90 + 360 * value / 100.0;
        var startPoint = PointOn(center, radius, -90);
        var endPoint = PointOn(center, radius, endAngle);
        var isFull = value >= 99.7;

        var glowPen = new Pen(new SolidColorBrush(Color.FromArgb(40, 34, 211, 238)), thickness + 10)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };

        var brush = Accent;
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };

        if (isFull)
        {
            dc.DrawEllipse(null, glowPen, center, radius, radius);
            dc.DrawEllipse(null, pen, center, radius, radius);
        }
        else
        {
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(startPoint, false, false);
                ctx.ArcTo(endPoint, new Size(radius, radius), 0, value > 50, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(null, glowPen, geometry);
            dc.DrawGeometry(null, pen, geometry);

            var dot = new SolidColorBrush(Color.FromArgb(255, 234, 242, 255));
            dot.Freeze();
            dc.DrawEllipse(dot, null, endPoint, 2.6, 2.6);
        }
    }

    private static Point PointOn(Point center, double radius, double angleDegrees)
    {
        var angle = angleDegrees * Math.PI / 180.0;
        return new Point(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius);
    }
}
