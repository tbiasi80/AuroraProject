using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class GanttPage : UserControl, IProjectPage
{
    public GanttPage()
    {
        InitializeComponent();
        Gantt.SelectionChanged += (_, _) => UpdateOverloadHint();
        Gantt.TaskActivated += (_, _) => EditSelected();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;
    private Project? Project => Vm?.Project;
    private ProjectTask? Selected => Gantt.SelectedTask;

    public void AttachProject(Project project)
    {
        Gantt.SetProject(project);
        if (Gantt.SelectedTaskId == null)
        {
            var preferred = project.Tasks
                .Where(t => t.Kind != TaskKind.Summary && t.Progress > 0 && t.Progress < 100)
                .OrderBy(t => t.Start)
                .FirstOrDefault() ?? project.Tasks.FirstOrDefault();
            if (preferred != null) Gantt.SelectTask(preferred.Id);
        }
        UpdateOverloadHint();
    }

    private void UpdateOverloadHint()
    {
        var task = Selected;
        if (task != null && task.HasResourceOverload)
        {
            OverloadHint.Text = $"⚠ {task.Name}: risorse in eccesso — {task.OverloadInfo}";
            OverloadHint.Visibility = Visibility.Visible;
        }
        else if (task != null && task.MaterialRiskInfo.Length > 0)
        {
            OverloadHint.Text = $"⚠ {task.Name}: {task.MaterialRiskInfo}";
            OverloadHint.Visibility = Visibility.Visible;
        }
        else if (task != null && task.IsOverdue)
        {
            OverloadHint.Text = $"⚠ {task.Name}: scaduta da {-task.DaysToDue} giorni";
            OverloadHint.Visibility = Visibility.Visible;
        }
        else if (task != null && task.IsDueSoon)
        {
            OverloadHint.Text = $"⏱ {task.Name}: scadenza tra {task.DaysToDue} giorni";
            OverloadHint.Visibility = Visibility.Visible;
        }
        else
        {
            OverloadHint.Text = "";
            OverloadHint.Visibility = Visibility.Collapsed;
        }
    }

    public void SelectTask(ProjectTask task) => Gantt.SelectTask(task.Id);

    private MainWindow? Host => Window.GetWindow(this) as MainWindow;

    private void AddTask_Click(object sender, RoutedEventArgs e)
    {
        if (Project == null) return;
        var dialog = new TaskDialog(Project, null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        var created = Vm!.AddTask(dialog.Result, Selected);
        Gantt.SelectTask(created.Id);
        Host?.ShowToast("Attività aggiunta");
    }

    private void EditSelected()
    {
        try
        {
            var project = Project;
            var task = Selected;
            if (project == null || task == null) return;
            var dialog = new TaskDialog(project, task) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true || dialog.Result == null) return;
            Vm!.UpdateTask(task, dialog.Result);
            Gantt.SelectTask(task.Id);
            Host?.ShowToast("Attività aggiornata");
        }
        catch (System.Exception ex)
        {
            Host?.ShowToast("Errore durante l'apertura dell'attività: " + ex.Message);
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e) => EditSelected();

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var project = Project;
        var task = Selected;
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

        var selectedId = task.ParentId;
        Vm!.DeleteTask(task);
        var next = Vm.Project.FindTask(selectedId) ?? Vm.Project.Tasks.FirstOrDefault();
        if (next != null) Gantt.SelectTask(next.Id);
        Host?.ShowToast("Attività eliminata");
    }

    private void Indent_Click(object sender, RoutedEventArgs e) => IndentSelected();

    private void Outdent_Click(object sender, RoutedEventArgs e) => OutdentSelected();

    private void IndentSelected()
    {
        var task = Selected;
        if (task == null) return;
        if (Vm!.IndentTask(task))
        {
            Gantt.SelectTask(task.Id);
            Host?.ShowToast("Attività raggruppata");
        }
        else
        {
            Host?.ShowToast("Serve un'attività precedente da raggruppare");
        }
    }

    private void OutdentSelected()
    {
        var task = Selected;
        if (task == null) return;
        if (Vm!.OutdentTask(task))
        {
            Gantt.SelectTask(task.Id);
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
        if (Selected != null) Gantt.SelectTask(Selected.Id);
        Host?.ShowToast("Date ricalcolate in base alle dipendenze");
    }

    private void SaveBaseline_Click(object sender, RoutedEventArgs e)
    {
        Vm?.SaveBaseline();
        if (Selected != null) Gantt.SelectTask(Selected.Id);
        Host?.ShowToast("Baseline salvata: le date attuali diventano il riferimento");
    }

    private void Export_Click(object sender, RoutedEventArgs e) => Host?.ExportCsvInteractive();

    protected override void OnKeyDown(KeyEventArgs e)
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
        base.OnKeyDown(e);
    }
}
