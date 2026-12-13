using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class NetworkView : UserControl, IProjectPage
{
    public NetworkView()
    {
        InitializeComponent();
        Network.TaskActivated += (_, _) => EditSelected();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private Project? Project => Vm?.Project;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    public void AttachProject(Project project)
    {
        Network.SetProject(project);
    }

    private void EditSelected()
    {
        var project = Project;
        if (project == null || !Network.SelectedTaskId.HasValue) return;
        var task = project.FindTask(Network.SelectedTaskId.Value);
        if (task == null) return;

        var dialog = new TaskDialog(project, task) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm!.UpdateTask(task, dialog.Result);
        Network.SelectTask(task.Id);
        Host?.ShowToast("Attività aggiornata");
    }

    private void AutoPlan_Click(object sender, RoutedEventArgs e)
    {
        Vm?.RefreshAll();
        Host?.ShowToast("Date ricalcolate in base alle dipendenze");
    }

    private void OpenTasks_Click(object sender, RoutedEventArgs e) => Host?.NavigateTo("tasks");

    private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (NetworkScale == null) return;
        var scale = e.NewValue / 100.0;
        NetworkScale.ScaleX = scale;
        NetworkScale.ScaleY = scale;
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => ZoomSlider.Value = Math.Min(150, ZoomSlider.Value + 10);

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => ZoomSlider.Value = Math.Max(60, ZoomSlider.Value - 10);
}
