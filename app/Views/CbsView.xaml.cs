using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public sealed class CbsItem
{
    public string Code { get; init; } = "";
    public string Label { get; init; } = "";
    public string Detail { get; init; } = "";
    public string AmountText { get; init; } = "";
    public string PercentText { get; init; } = "";
    public double Percent { get; init; }
    public FontWeight Weight { get; init; } = FontWeights.Normal;
    public Brush AccentBrush { get; init; } = Brushes.Cyan;
    public bool IsExpanded { get; set; } = true;
    public ObservableCollection<CbsItem> Children { get; } = new();
}

public partial class CbsView : UserControl, IProjectPage
{
    private readonly ObservableCollection<CbsItem> _roots = new();
    private Project? _project;

    public CbsView()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(Build);
        CbsTree.ItemsSource = _roots;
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
        _roots.Clear();
        if (_project == null) return;

        var total = Math.Max(1m, _project.Summary.TotalCost);
        var people = _project.Resources.Where(r => r.Kind == ResourceKind.Work).Sum(r => r.Cost);
        var materials = _project.Resources.Where(r => r.Kind == ResourceKind.Material).Sum(r => r.Cost);
        var fixedCost = _project.Summary.FixedCost;
        var other = total - people - materials - fixedCost;

        var categories = Node("01", "PER CATEGORIA", "", total, 100,
            ThemeColors.Brush("C22D3EE"), FontWeights.SemiBold);
        categories.Children.Add(Item("01", "Costi del personale", people, total, "Risorse di lavoro", "#22D3EE", true));
        categories.Children.Add(Item("02", "Materiali e servizi", materials, total, "Risorse materiali", "#A78BFA", true));
        categories.Children.Add(Item("03", "Costi fissi", fixedCost, total, "Somme non attribuite a risorse", "#FBBF24", true));
        if (other > 0.01m)
            categories.Children.Add(Item("04", "Altre differenze", other, total, "Resto del budget", "#869AB4", false));
        _roots.Add(categories);

        var packages = Node("02", "PER WORK PACKAGE", "", total, 100,
            ThemeColors.Brush("C34D399"), FontWeights.SemiBold);
        foreach (var phase in _project.Tasks
                     .Where(t => t.Kind == TaskKind.Summary || t.Children.Count > 0)
                     .OrderBy(t => t.Wbs))
            packages.Children.Add(Item(phase.Wbs, phase.Name, phase.Cost, total,
                $"{phase.DurationDays} gg · {phase.Progress:0}%", "#34D399", false));
        _roots.Add(packages);

        var resources = Node("03", "PER RISORSA", "", total, 100,
            ThemeColors.Brush("CF472B6"), FontWeights.SemiBold);
        foreach (var resource in _project.Resources.Where(r => r.Cost > 0).OrderByDescending(r => r.Cost))
            resources.Children.Add(Item(resource.Initials, resource.Name, resource.Cost, total,
                resource.Kind == ResourceKind.Work ? "Persona" : "Materiale",
                Theme.ForIndex(resource.AccentIndex), false));
        _roots.Add(resources);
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

    private void ExpandAll_Click(object sender, RoutedEventArgs e) => SetExpanded(CbsTree, true);
    private void CollapseAll_Click(object sender, RoutedEventArgs e) => SetExpanded(CbsTree, false);

    private static CbsItem Node(string code, string label, string detail, decimal amount,
        decimal total, Brush brush, FontWeight weight)
    {
        var percent = (double)(amount / total * 100);
        return new CbsItem
        {
            Code = code,
            Label = label,
            Detail = detail,
            AmountText = MainViewModel.FormatMoney(amount),
            PercentText = $"{percent:0}%",
            Percent = Math.Clamp(percent, 0, 100),
            Weight = weight,
            AccentBrush = brush
        };
    }

    private static CbsItem Item(string code, string label, decimal amount, decimal total,
        string detail, string color, bool bold)
        => Node(code, label, detail, amount, total, DisplayFactory.Brush(color),
            bold ? FontWeights.SemiBold : FontWeights.Normal);
}
