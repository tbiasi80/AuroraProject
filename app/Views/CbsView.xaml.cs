using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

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
}

public partial class CbsView : UserControl, IProjectPage
{
    private readonly ObservableCollection<CbsItem> _categories = new();
    private readonly ObservableCollection<CbsItem> _packages = new();
    private readonly ObservableCollection<CbsItem> _resources = new();
    private Project? _project;

    public CbsView()
    {
        InitializeComponent();
        CategoryList.ItemsSource = _categories;
        PackageList.ItemsSource = _packages;
        ResourceList.ItemsSource = _resources;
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
        _categories.Clear();
        _packages.Clear();
        _resources.Clear();
        if (_project == null) return;

        var total = Math.Max(1m, _project.Summary.TotalCost);
        var people = _project.Resources.Where(r => r.Kind == ResourceKind.Work).Sum(r => r.Cost);
        var materials = _project.Resources.Where(r => r.Kind == ResourceKind.Material).Sum(r => r.Cost);
        var fixedCost = _project.Summary.FixedCost;
        var other = total - people - materials - fixedCost;

        AddCategory("01", "Costi del personale", people, total, "Risorse di lavoro",
            DisplayFactory.Brush("#22D3EE"), FontWeights.SemiBold);
        AddCategory("02", "Materiali e servizi", materials, total, "Risorse materiali",
            DisplayFactory.Brush("#A78BFA"), FontWeights.SemiBold);
        AddCategory("03", "Costi fissi", fixedCost, total, "Somme non attribuite a risorse",
            DisplayFactory.Brush("#FBBF24"), FontWeights.SemiBold);
        if (other > 0.01m)
            AddCategory("04", "Altre differenze", other, total, "Resto del budget",
                DisplayFactory.Brush("#869AB4"), FontWeights.Normal);

        var summaries = _project.Tasks
            .Where(t => t.Kind == TaskKind.Summary || t.Children.Count > 0)
            .OrderBy(t => t.Wbs).ToList();
        foreach (var phase in summaries)
            AddPackage(phase.Wbs, phase.Name, phase.Cost, total,
                $"{phase.DurationDays} gg · {phase.Progress:0}%");

        foreach (var resource in _project.Resources.Where(r => r.Cost > 0).OrderByDescending(r => r.Cost))
        {
            var percent = (double)(resource.Cost / total * 100);
            _resources.Add(new CbsItem
            {
                Code = resource.Initials,
                Label = resource.Name,
                Detail = resource.Kind == ResourceKind.Work ? "Persona" : "Materiale",
                AmountText = MainViewModel.FormatMoney(resource.Cost),
                PercentText = $"{percent:0}%",
                Percent = Math.Clamp(percent, 0, 100),
                AccentBrush = DisplayFactory.Brush(Theme.ForIndex(resource.AccentIndex))
            });
        }
    }

    private void AddCategory(string code, string label, decimal amount, decimal total,
        string detail, Brush brush, FontWeight weight)
    {
        var percent = (double)(amount / total * 100);
        _categories.Add(new CbsItem
        {
            Code = code,
            Label = label,
            Detail = detail,
            AmountText = MainViewModel.FormatMoney(amount),
            PercentText = $"{percent:0}%",
            Percent = Math.Clamp(percent, 0, 100),
            Weight = weight,
            AccentBrush = brush
        });
    }

    private void AddPackage(string code, string label, decimal amount, decimal total, string detail)
    {
        var percent = (double)(amount / total * 100);
        _packages.Add(new CbsItem
        {
            Code = code,
            Label = label,
            Detail = detail,
            AmountText = MainViewModel.FormatMoney(amount),
            PercentText = $"{percent:0}%",
            Percent = Math.Clamp(percent, 0, 100),
            AccentBrush = DisplayFactory.Brush("#34D399")
        });
    }
}
