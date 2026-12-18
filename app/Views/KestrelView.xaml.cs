using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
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
    public Brush DeltaBrush { get; init; } = Brushes.Cyan;
    public IReadOnlyList<double> Values { get; init; } = Array.Empty<double>();
}

public sealed class KestrelPhase
{
    public string Wbs { get; init; } = "";
    public string Name { get; init; } = "";
    public double Percent { get; init; }
    public string PercentText { get; init; } = "";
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
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private Project? _project;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    public KestrelView()
    {
        InitializeComponent();
        KpiList.ItemsSource = _kpis;
        PhaseList.ItemsSource = _phases;
        MetricList.ItemsSource = _metrics;
        _clock.Tick += (_, _) => ClockText.Text = DateTime.Now.ToString("HH:mm:ss");
        _clock.Start();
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

        var total = Math.Max(1, s.TaskCount);
        var availability = 100.0 * (1 - s.LateCount / (double)total);
        var performance = s.Progress;
        var quality = 100.0 * s.DoneCount / total;
        var health = (availability + performance + quality) / 3;
        HealthGauge.Value = health;
        HealthGauge.Label = health.ToString("0.0", It);
        HealthGauge.SubLabel = "INDICE DI SALUTE";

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
                Wbs = phase.Name.Length > 0 ? "WBS" : "",
                Name = phase.Name,
                Percent = phase.Progress,
                PercentText = phase.ProgressText,
                BarBrush = ThemeColors.Brush("C22D3EE")
            });
        PhaseTitle.Text = vm.PhaseItems.Count > 0 ? vm.PhaseItems[0].Name : "Fase corrente";

        var series = Enumerable.Range(0, 12)
            .Select(i => 20 + 55 * Math.Abs(Math.Sin(i * 0.7 + s.Progress / 40.0)))
            .ToArray();
        _kpis.Clear();
        _kpis.Add(new KestrelKpi { Label = "ATTIVITÀ", Value = s.TaskCount.ToString(), Unit = "task",
            Delta = s.CriticalCount + " critiche", DeltaBrush = ThemeColors.Brush("CFB7185"), Values = series });
        _kpis.Add(new KestrelKpi { Label = "AVANZAMENTO", Value = s.Progress.ToString("0.0", It), Unit = "%",
            Delta = s.DoneCount + " fatte", DeltaBrush = ThemeColors.Brush("C34D399"), Values = series.Reverse().ToArray() });
        _kpis.Add(new KestrelKpi { Label = "GIORNI", Value = s.WorkingDays.ToString(), Unit = "gg",
            Delta = "piano", DeltaBrush = ThemeColors.Brush("C22D3EE"), Values = series.Select(v => v * 0.7).ToArray() });
        _kpis.Add(new KestrelKpi { Label = "RISORSE", Value = s.ResourceCount.ToString(), Unit = "unità",
            Delta = "team", DeltaBrush = ThemeColors.Brush("CA78BFA"), Values = series.Select(v => v * 0.5).ToArray() });
        _kpis.Add(new KestrelKpi { Label = "BUDGET", Value = s.TotalCost.ToString("N0", It), Unit = "€",
            Delta = vm.BudgetText, DeltaBrush = ThemeColors.Brush("CFBBF24"), Values = series.Select(v => v * 1.2).ToArray() });
    }

    private void GoDashboard(object sender, RoutedEventArgs e) => Host?.NavigateTo("dashboard");
    private void GoTasks(object sender, RoutedEventArgs e) => Host?.NavigateTo("tasks");
    private void GoGantt(object sender, RoutedEventArgs e) => Host?.NavigateTo("gantt");
    private void GoResources(object sender, RoutedEventArgs e) => Host?.NavigateTo("resources");
    private void GoLoad(object sender, RoutedEventArgs e) => Host?.NavigateTo("load");
    private void GoSuppliers(object sender, RoutedEventArgs e) => Host?.NavigateTo("suppliers");
    private void GoOrders(object sender, RoutedEventArgs e) => Host?.NavigateTo("orders");
    private void GoSettings(object sender, RoutedEventArgs e) => Host?.NavigateTo("settings");
}
