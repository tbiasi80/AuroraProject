using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public sealed class PbsItem
{
    public string Code { get; init; } = "";
    public string Label { get; init; } = "";
    public string Dates { get; init; } = "";
    public string ProgressText { get; init; } = "";
    public double Progress { get; init; }
    public FontWeight Weight { get; init; } = FontWeights.Normal;
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
    public Thickness Indent { get; init; }
    public bool IsExpanded { get; set; } = true;
    public ObservableCollection<PbsItem> Children { get; } = new();
}

public partial class PbsView : UserControl, IProjectPage
{
    private readonly ObservableCollection<PbsItem> _items = new();
    private Project? _project;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public PbsView()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(Build);
        PbsList.ItemsSource = _items;
    }

    public void AttachProject(Project project)
    {
        if (_project != null) _project.Changed -= OnChanged;
        _project = project;
        _project.Changed += OnChanged;
        Build();
    }

    private void OnChanged() => Build();

    private void Build()
    {
        _items.Clear();
        if (_project == null) return;

        var root = Create("PRODOTTO", _project.Name, "", "", 100,
            FontWeights.SemiBold, ThemeColors.Brush("C34D399"));
        _items.Add(root);

        var summaries = _project.Tasks
            .Where(t => t.Kind == TaskKind.Summary || t.Children.Count > 0)
            .OrderBy(t => t.Wbs).ToList();

        foreach (var phase in summaries)
        {
            var children = phase.Children.Count > 0
                ? phase.Children
                : _project.Tasks.Where(t => t.ParentId == phase.Id).ToList();
            var phaseNode = Create(phase.Wbs, phase.Name, $"{children.Count} componenti",
                DateRange(phase), phase.Progress, FontWeights.SemiBold,
                ThemeColors.Brush("C22D3EE"));
            root.Children.Add(phaseNode);

            foreach (var child in children.OrderBy(t => t.Wbs))
                phaseNode.Children.Add(Create(child.Wbs, child.Name, Kind(child),
                    DateRange(child), child.Progress, FontWeights.Normal,
                    DisplayFactory.Brush(child.Kind == TaskKind.Milestone ? "#A78BFA" : "#8FA4BC")));
        }

        var standalone = _project.Tasks.Where(t => t.ParentId == 0 &&
            t.Kind != TaskKind.Summary && !summaries.Contains(t)).OrderBy(t => t.Wbs);
        foreach (var task in standalone)
            root.Children.Add(Create(task.Wbs, task.Name, Kind(task), DateRange(task),
                task.Progress, FontWeights.Normal, ThemeColors.Brush("C8FA4BC")));
    }

    private static void SetExpanded(ItemsControl parent, bool expanded)
    {
        foreach (var item in parent.Items)
        {
            if (parent.ItemContainerGenerator.ContainerFromItem(item) is not TreeViewItem node) continue;
            node.IsExpanded = expanded;
            SetExpanded(node, expanded);
        }
    }

    private void ExpandAll_Click(object sender, RoutedEventArgs e) => SetExpanded(PbsList, true);
    private void CollapseAll_Click(object sender, RoutedEventArgs e) => SetExpanded(PbsList, false);

    private static string Kind(ProjectTask task) => task.Kind switch
    {
        TaskKind.Milestone => "Milestone",
        TaskKind.Summary => "Fase",
        _ => "Componente"
    };

    private static string DateRange(ProjectTask task) =>
        $"{task.Start:dd MMM} - {task.Finish:dd MMM}";

    private static PbsItem Create(string code, string label, string meta, string dates,
        double progress, FontWeight weight, Brush brush)
    {
        return new PbsItem
        {
            Code = code,
            Label = label,
            Dates = string.IsNullOrWhiteSpace(meta) ? dates : meta + " · " + dates,
            ProgressText = $"{progress:0}%",
            Progress = Math.Clamp(progress, 0, 100),
            Weight = weight,
            AccentBrush = brush
        };
    }
}
