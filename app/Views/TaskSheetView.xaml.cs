using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class TaskSheetView : UserControl, IProjectPage
{
    public TaskSheetView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private Project? Project => Vm?.Project;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    private ProjectTask? SelectedTask
    {
        get
        {
            if (TaskList.SelectedItem is not TaskRowItem row) return null;
            return Project?.FindTask(row.Id);
        }
    }

    public void AttachProject(Project project)
    {
        var preferred = project.Tasks
            .Where(t => t.Kind != TaskKind.Summary && t.Progress > 0 && t.Progress < 100)
            .OrderBy(t => t.Start)
            .FirstOrDefault() ?? project.Tasks.FirstOrDefault();
        if (preferred != null) SelectTask(preferred);
    }

    public void SelectTask(ProjectTask task)
    {
        SelectRow(task.Id);
    }

    private static TreeViewItem? FindContainer(ItemsControl parent, object item)
    {
        foreach (var candidate in parent.Items)
        {
            var container = parent.ItemContainerGenerator.ContainerFromItem(candidate) as TreeViewItem;
            if (container == null) continue;
            if (ReferenceEquals(candidate, item)) return container;
            var nested = FindContainer(container, item);
            if (nested != null) return nested;
        }
        return null;
    }

    private void SelectRow(int id)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            var row = Vm?.FindTaskRow(id);
            if (row == null) return;
            var container = FindContainer(TaskList, row);
            if (container == null) return;
            container.IsSelected = true;
            container.BringIntoView();
        }), DispatcherPriority.Loaded);
    }

    private void AddTask_Click(object sender, RoutedEventArgs e)
    {
        if (Project == null) return;
        var dialog = new TaskDialog(Project, null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        var created = Vm!.AddTask(dialog.Result, SelectedTask);
        SelectRow(created.Id);
        Host?.ShowToast("Attività aggiunta");
    }

    private void EditSelected()
    {
        var project = Project;
        var task = SelectedTask;
        if (project == null || task == null) return;
        var dialog = new TaskDialog(project, task) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm!.UpdateTask(task, dialog.Result);
        SelectRow(task.Id);
        Host?.ShowToast("Attività aggiornata");
    }

    private void Edit_Click(object sender, RoutedEventArgs e) => EditSelected();

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var project = Project;
        var task = SelectedTask;
        if (project == null || task == null) return;

        var count = 1;
        var ids = new HashSet<int> { task.Id };
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var t in project.Tasks)
            {
                if (t.ParentId != 0 && ids.Contains(t.ParentId) && ids.Add(t.Id))
                {
                    changed = true;
                    count++;
                }
            }
        }

        var message = count > 1
            ? $"Eliminare \"{task.Name}\" e le {count - 1} attività collegate?"
            : $"Eliminare l'attività \"{task.Name}\"?";
        if (MessageBox.Show(Window.GetWindow(this), message, "Aurora Plan",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        var parentId = task.ParentId;
        Vm!.DeleteTask(task);
        var next = Vm.Project.FindTask(parentId) ?? Vm.Project.Tasks.FirstOrDefault();
        if (next != null) SelectRow(next.Id);
        Host?.ShowToast("Attività eliminata");
    }

    private void Indent_Click(object sender, RoutedEventArgs e) => IndentSelected();

    private void Outdent_Click(object sender, RoutedEventArgs e) => OutdentSelected();

    private void IndentSelected()
    {
        var task = SelectedTask;
        if (task == null) return;
        if (Vm!.IndentTask(task))
        {
            SelectRow(task.Id);
            Host?.ShowToast("Attività raggruppata");
        }
        else
        {
            Host?.ShowToast("Serve un'attività precedente da raggruppare");
        }
    }

    private void OutdentSelected()
    {
        var task = SelectedTask;
        if (task == null) return;
        if (Vm!.OutdentTask(task))
        {
            SelectRow(task.Id);
            Host?.ShowToast("Attività spostata al livello superiore");
        }
        else
        {
            Host?.ShowToast("L'attività è già al primo livello");
        }
    }

    private void AutoPlan_Click(object sender, RoutedEventArgs e)
    {
        Vm?.RefreshAll();
        var id = SelectedTask?.Id;
        if (id.HasValue) SelectRow(id.Value);
        Host?.ShowToast("Date ricalcolate in base alle dipendenze");
    }

    private void Export_Click(object sender, RoutedEventArgs e) => Host?.ExportCsvInteractive();

    private void OpenInGantt_Click(object sender, RoutedEventArgs e)
    {
        var task = SelectedTask;
        if (task == null) return;
        Host?.OpenTaskInGantt(task);
    }

    private void TaskList_SelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        // La selezione alimenta i comandi della barra; non serve altro.
    }

    private void TaskList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedTask != null) EditSelected();
    }

    private void TaskList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete)
        {
            Delete_Click(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            EditSelected();
            e.Handled = true;
        }
    }
}
