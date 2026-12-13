using System.Windows;
using System.Windows.Controls;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class ReportView : UserControl
{
    public ReportView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    private void Export_Click(object sender, RoutedEventArgs e) => Host?.ExportCsvInteractive();

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Vm?.RefreshAll();
        Host?.ShowToast("Report aggiornato");
    }
}
