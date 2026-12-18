using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public partial class ResourceLoadView : UserControl, IProjectPage
{
    private readonly ObservableCollection<ProjectResource> _resources = new();
    private Project? _project;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    public ResourceLoadView()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(Reload);
        ResourceList.ItemsSource = _resources;
        ResourceList.SelectionChanged += (_, _) => UpdateDetails();
    }

    public void AttachProject(Project project)
    {
        if (_project != null) _project.Changed -= OnProjectChanged;
        _project = project;
        _project.Changed += OnProjectChanged;
        Reload();
    }

    private void OnProjectChanged() => Reload();

    private void Redistribute_Click(object sender, RoutedEventArgs e)
    {
        var vm = Vm;
        if (vm == null) return;
        var count = vm.CountTasksToRebalance();
        if (count == 0)
        {
            Host?.ShowToast("Nessuna sovrallocazione da correggere");
            return;
        }
        var answer = MessageBox.Show(Window.GetWindow(this),
            $"{count} attività superano la capacità giornaliera. Allungarne la durata per distribuire il carico " +
            "mantenendo lo sforzo totale? Le dipendenze verranno ricalcolate.",
            "Ribilanciamento del carico", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        var changed = vm.RedistributeLoad();
        Reload();
        Host?.ShowToast($"Carico ribilanciato: {changed} attività aggiornate");
    }

    private void Reload()
    {
        if (_project == null) return;
        var selectedId = (ResourceList.SelectedItem as ProjectResource)?.Id;
        _resources.Clear();
        foreach (var resource in _project.Resources.Where(r => r.Kind == ResourceKind.Work))
            _resources.Add(resource);

        if (selectedId.HasValue)
        {
            var again = _resources.FirstOrDefault(r => r.Id == selectedId.Value);
            if (again != null) { ResourceList.SelectedItem = again; UpdateDetails(); return; }
        }
        if (_resources.Count > 0) ResourceList.SelectedIndex = 0;
        else UpdateDetails();
    }

    private void UpdateDetails()
    {
        var resource = ResourceList.SelectedItem as ProjectResource;
        Chart.Series = resource?.LoadSeries;
        UtilText.Text = resource == null ? "—" : $"{resource.UtilizationPercent:F0}%";
        PeakText.Text = resource == null ? "—" : $"{resource.PeakLoad:F0%}";
        OverText.Text = resource == null ? "—" : resource.OverloadDays.ToString();

        var alerts = new List<object>();
        if (resource != null)
        {
            foreach (var day in resource.LoadSeries.Where(s => s.IsOverload))
            {
                alerts.Add(new
                {
                    DateText = day.Date.ToString("dd/MM/yyyy", It),
                    DetailText = $"{day.Load:0.0} h allocate / {day.Capacity:0.0} h disponibili " +
                                 $"(+{day.Load - day.Capacity:0.0} h)",
                    TaskText = day.CausedBy
                });
            }
        }
        OverloadList.ItemsSource = alerts;
    }
}
