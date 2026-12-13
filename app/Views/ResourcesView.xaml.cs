using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class ResourcesView : UserControl
{
    public ResourcesView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    private void AddResource_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null) return;
        var dialog = new ResourceDialog(Vm.Project, null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.AddResource(dialog.Result);
        Host?.ShowToast("Risorsa aggiunta");
    }

    private void EditResource_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null || sender is not Button { Tag: int id }) return;
        var resource = Vm.Project.FindResource(id);
        if (resource == null) return;
        var dialog = new ResourceDialog(Vm.Project, resource) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.UpdateResource(resource, dialog.Result);
        Host?.ShowToast("Risorsa aggiornata");
    }

    private void DeleteResource_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null || sender is not Button { Tag: int id }) return;
        var resource = Vm.Project.FindResource(id);
        if (resource == null) return;
        if (MessageBox.Show(Window.GetWindow(this),
                $"Eliminare la risorsa \"{resource.Name}\"?\nLe assegnazioni collegate verranno rimosse.",
                "Aurora Plan", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Vm.DeleteResource(resource);
        Host?.ShowToast("Risorsa eliminata");
    }

    private void Export_Click(object sender, RoutedEventArgs e) => Host?.ExportCsvInteractive();
}
