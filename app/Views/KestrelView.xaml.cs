using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public sealed class KestrelKpi
{
    public string Label { get; init; } = "";
    public string Value { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Delta { get; init; } = "";
    public string Detail { get; init; } = "";
    public Brush DeltaBrush { get; init; } = Brushes.Cyan;
}

public sealed class KestrelPhase
{
    public string Name { get; init; } = "";
    public string DatesText { get; init; } = "";
    public string TaskCountText { get; init; } = "";
    public double Percent { get; init; }
    public string ProgressText { get; init; } = "";
    public Brush BarBrush { get; init; } = Brushes.Cyan;
}

public sealed class KestrelMetric
{
    public string Label { get; init; } = "";
    public string ValueText { get; init; } = "";
}

public partial class KestrelView : UserControl, IProjectPage
{
    private readonly ObservableCollection<KestrelKpi> _kpis = new();
    private readonly ObservableCollection<KestrelPhase> _phases = new();
    private readonly ObservableCollection<KestrelMetric> _metrics = new();
    private Project? _project;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    private MainViewModel? Vm => DataContext as MainViewModel;

    public KestrelView()
    {
        InitializeComponent();
        KpiList.ItemsSource = _kpis;
        PhaseList.ItemsSource = _phases;
        MetricList.ItemsSource = _metrics;
    }

    public void AttachProject(Project project)
    {
        if (_project != null) _project.Changed -= OnChanged;
        _project = project;
        _project.Changed += OnChanged;
        Build();
    }

    private void OnChanged() => Dispatcher.Invoke(Build);

    private void Build()
    {
        var vm = Vm;
        var project = _project;
        if (vm == null || project == null) return;
        var s = project.Summary;

        ProjectTitle.Text = project.Name;
        StatusText.Text = s.LateCount > 0 ? $"{s.LateCount} attività in ritardo" : "All systems nominal";
        StatusText.Foreground = s.LateCount > 0 ? ThemeColors.Brush("CFBBF24") : ThemeColors.Brush("C34D399");

        var total = s.TaskCount;
        double availability, performance, quality, health;
        if (total == 0)
        {
            availability = performance = quality = health = 0;
        }
        else
        {
            availability = 100.0 * (1 - s.LateCount / (double)total);
            performance = s.Progress;
            quality = 100.0 * s.DoneCount / total;
            health = (availability + performance + quality) / 3;
        }
        HealthGauge.Value = health;
        HealthGauge.Label = total == 0 ? "—" : health.ToString("0.0", It);
        HealthGauge.SubLabel = total == 0 ? "NESSUNA ATTIVITÀ" : "INDICE SINTETICO";

        _metrics.Clear();
        _metrics.Add(new KestrelMetric { Label = "Disponibilità", ValueText = availability.ToString("0.0", It) + " %" });
        _metrics.Add(new KestrelMetric { Label = "Performance", ValueText = performance.ToString("0.0", It) + " %" });
        _metrics.Add(new KestrelMetric { Label = "Qualità", ValueText = quality.ToString("0.0", It) + " %" });
        _metrics.Add(new KestrelMetric { Label = "Attività", ValueText = s.TaskCount.ToString() });
        _metrics.Add(new KestrelMetric { Label = "Completate", ValueText = s.DoneCount.ToString() });

        _phases.Clear();
        foreach (var phase in vm.PhaseItems.Take(8))
            _phases.Add(new KestrelPhase
            {
                Name = phase.Name,
                DatesText = phase.DatesText,
                TaskCountText = phase.TaskCountText,
                Percent = phase.Progress,
                ProgressText = phase.ProgressText,
                BarBrush = ThemeColors.Brush("C22D3EE")
            });
        PhaseTitle.Text = vm.PhaseItems.Count > 0 ? vm.PhaseItems[0].Name : "Fase corrente";

        _kpis.Clear();
        _kpis.Add(new KestrelKpi
        {
            Label = "ATTIVITÀ", Value = s.TaskCount.ToString(), Unit = "task",
            Delta = s.CriticalCount + " critiche", DeltaBrush = ThemeColors.Brush("CFB7185"),
            Detail = $"{s.DoneCount} completate su {s.TaskCount} pianificate"
        });
        _kpis.Add(new KestrelKpi
        {
            Label = "AVANZAMENTO", Value = s.Progress.ToString("0.0", It), Unit = "%",
            Delta = s.DoneCount + " fatte", DeltaBrush = ThemeColors.Brush("C34D399"),
            Detail = $"avanzamento medio del piano ({vm.WeeksText})"
        });
        _kpis.Add(new KestrelKpi
        {
            Label = "GIORNI", Value = s.WorkingDays.ToString(), Unit = "gg",
            Delta = "piano", DeltaBrush = ThemeColors.Brush("C22D3EE"),
            Detail = $"{vm.RemainingDaysText} residui · fine prevista {vm.FinishText}"
        });
        _kpis.Add(new KestrelKpi
        {
            Label = "RISORSE", Value = s.ResourceCount.ToString(), Unit = "unità",
            Delta = "team", DeltaBrush = ThemeColors.Brush("CA78BFA"),
            Detail = $"{vm.EffortText} di sforzo pianificato"
        });
        _kpis.Add(new KestrelKpi
        {
            Label = "BUDGET", Value = s.TotalCost.ToString("N0", It), Unit = "€",
            Delta = vm.BudgetText, DeltaBrush = ThemeColors.Brush("CFBBF24"),
            Detail = vm.CostDetailText
        });
    }
}
