using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;

namespace AuroraPlan.ViewModels;

public sealed class MilestoneItem
{
    public string Name { get; init; } = "";
    public string DayText { get; init; } = "";
    public string MonthText { get; init; } = "";
    public string RelativeText { get; init; } = "";
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
}

public sealed class PhaseItem
{
    public string Name { get; init; } = "";
    public string DatesText { get; init; } = "";
    public string ProgressText { get; init; } = "";
    public string TaskCountText { get; init; } = "";
    public double Progress { get; init; }
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
}

public sealed class UpcomingItem
{
    public string Name { get; init; } = "";
    public string DateText { get; init; } = "";
    public string RelativeText { get; init; } = "";
    public string PhaseText { get; init; } = "";
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
    public Brush StatusBrush { get; init; } = Brushes.Cyan;
}

public sealed class TaskRowItem
{
    public int Id { get; init; }
    public string Wbs { get; init; } = "";
    public string Name { get; init; } = "";
    public string KindGlyph { get; init; } = "•";
    public string DurationText { get; init; } = "";
    public string StartText { get; init; } = "";
    public string FinishText { get; init; } = "";
    public string PredecessorText { get; init; } = "—";
    public string ResourceText { get; init; } = "—";
    public string ProgressText { get; init; } = "0%";
    public string CostText { get; init; } = "€ 0";
    public string SlackText { get; init; } = "";
    public double Progress { get; init; }
    public Thickness Indent { get; init; }
    public Brush NameBrush { get; init; } = Brushes.White;
    public Brush GlyphBrush { get; init; } = Brushes.Cyan;
    public Brush StatusBrush { get; init; } = Brushes.Cyan;
    public bool IsSummary { get; init; }
    public bool HasBaseline { get; init; }
    public bool IsExpanded { get; set; } = true;
    public ObservableCollection<TaskRowItem> Children { get; } = new();
}

public sealed class SupplierRowItem
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Detail { get; init; } = "";
    public string LeadText { get; init; } = "";
    public string OrdersText { get; init; } = "";
    public string SpendText { get; init; } = "";
}

public sealed class OrderRowItem
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string SupplierName { get; init; } = "";
    public string OrderedText { get; init; } = "";
    public string ExpectedText { get; init; } = "";
    public string ReadyText { get; init; } = "";
    public string StatusText { get; init; } = "";
    public string TotalText { get; init; } = "";
    public string RiskText { get; init; } = "";
    public Brush RiskBrush { get; init; } = Brushes.Transparent;
}

public sealed class ResourceBudgetItem
{
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public string Initials { get; init; } = "";
    public string SpentText { get; init; } = "";
    public string TotalText { get; init; } = "";
    public string PercentText { get; init; } = "";
    public double Percent { get; init; }
    public double CommittedPercent { get; init; }
    public string CommittedText { get; init; } = "";
    public Brush BarBrush { get; init; } = Brushes.Cyan;
}

public sealed class ResourceLoadItem
{    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public string Initials { get; init; } = "";
    public string KindLabel { get; init; } = "";
    public string RateText { get; init; } = "";
    public string LoadText { get; init; } = "";
    public string TasksText { get; init; } = "";
    public string CostText { get; init; } = "";
    public double LoadPercent { get; init; }
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
    public Brush AvatarBrush { get; init; } = Brushes.Cyan;
}

public sealed class ReportPhaseItem
{
    public string Name { get; init; } = "";
    public string CostText { get; init; } = "";
    public string PercentText { get; init; } = "";
    public double Percent { get; init; }
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
}

public sealed class ReportResourceItem
{
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public string CostText { get; init; } = "";
    public string HoursText { get; init; } = "";
    public double LoadPercent { get; init; }
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
}

public static class DisplayFactory
{
    public static Brush Brush(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public static Brush Gradient(string hexA, string hexB)
    {
        var brush = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(hexA),
            (Color)ColorConverter.ConvertFromString(hexB),
            new System.Windows.Point(0, 0),
            new System.Windows.Point(1, 1));
        brush.Freeze();
        return brush;
    }

    public static Brush ResourceBrush(ProjectResource resource) => Brush(Theme.ForIndex(resource.AccentIndex));

    public static Brush ResourceGradient(ProjectResource resource)
    {
        var start = Theme.ForIndex(resource.AccentIndex);
        var end = Theme.ForIndex(resource.AccentIndex + 3);
        return Gradient(start + "DD", end + "AA");
    }

    public static Brush TaskBrush(ProjectTask task)
    {
        if (task.IsCritical && !task.IsDone) return ThemeColors.Brush("CFB7185");
        if (task.Progress >= 99.9) return ThemeColors.Brush("C34D399");
        if (task.Progress > 0) return ThemeColors.Brush("C22D3EE");
        return ThemeColors.Brush("C869AB4");
    }
}

