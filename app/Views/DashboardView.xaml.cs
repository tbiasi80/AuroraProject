using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public partial class DashboardView : UserControl, IProjectPage
{
    private Project? _project;

    public DashboardView()
    {
        InitializeComponent();
        ApplyTheme();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(() =>
        {
            ApplyTheme();
            Vm?.RefreshAll();
        });
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    public void AttachProject(Project project)
    {
        _project = project;
        KestrelContent.AttachProject(project);
        ApplyTheme();
    }

    /// <summary>
    /// Il tema Kestrel non è una pagina separata: sostituisce il layout della
    /// dashboard esistente, mantenendo la voce "Panoramica" del menu laterale.
    /// </summary>
    public void ApplyTheme()
    {
        if (ClassicLayout == null || KestrelContent == null) return;
        var kestrel = ThemeManager.Name.Contains("Kestrel", StringComparison.OrdinalIgnoreCase);
        ClassicLayout.Visibility = kestrel ? Visibility.Collapsed : Visibility.Visible;
        KestrelContent.Visibility = kestrel ? Visibility.Visible : Visibility.Collapsed;
        if (kestrel && _project != null) KestrelContent.AttachProject(_project);
    }

    private void AutoPlan_Click(object sender, RoutedEventArgs e)
    {
        Vm?.RefreshAll();
        Host?.ShowToast("Date ricalcolate in base alle dipendenze");
    }

    private void GoToGantt_Click(object sender, RoutedEventArgs e) => Host?.NavigateTo("gantt");
}
