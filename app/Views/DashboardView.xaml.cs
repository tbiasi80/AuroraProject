using System.Windows;
using System.Windows.Controls;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(() => Vm?.RefreshAll());
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    private void AutoPlan_Click(object sender, RoutedEventArgs e)
    {
        Vm?.RefreshAll();
        Host?.ShowToast("Date ricalcolate in base alle dipendenze");
    }

    private void GoToGantt_Click(object sender, RoutedEventArgs e) => Host?.NavigateTo("gantt");
}
