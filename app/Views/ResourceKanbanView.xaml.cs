using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;

namespace AuroraPlan.Views;

public sealed class KanbanCard
{
    public ProjectTask Task { get; init; } = new();
    public string Wbs { get; init; } = "";
    public string Name { get; init; } = "";
    public string KindLabel { get; init; } = "";
    public string DateText { get; init; } = "";
    public string ProgressText { get; init; } = "";
    public string DueText { get; init; } = "";
    public Brush DueBrush { get; init; } = Brushes.Transparent;
}

public partial class ResourceKanbanView : UserControl, IProjectPage
{
    private readonly ObservableCollection<ProjectResource> _resources = new();
    private readonly ObservableCollection<KanbanCard> _todo = new();
    private readonly ObservableCollection<KanbanCard> _doing = new();
    private readonly ObservableCollection<KanbanCard> _done = new();
    private Project? _project;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Brush OverdueBrush = new SolidColorBrush(Color.FromRgb(251, 113, 133));
    private static readonly Brush DueSoonBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));

    public ResourceKanbanView()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(Reload);
        ResourceList.ItemsSource = _resources;
        TodoList.ItemsSource = _todo;
        DoingList.ItemsSource = _doing;
        DoneList.ItemsSource = _done;
        ResourceList.SelectionChanged += (_, _) => BuildCards();
    }

    public void AttachProject(Project project)
    {
        if (_project != null) _project.Changed -= OnProjectChanged;
        _project = project;
        _project.Changed += OnProjectChanged;
        Reload();
    }

    private void OnProjectChanged() => Reload();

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
            if (again != null) { ResourceList.SelectedItem = again; BuildCards(); return; }
        }
        if (_resources.Count > 0) ResourceList.SelectedIndex = 0;
        else BuildCards();
    }

    private void BuildCards()
    {
        _todo.Clear();
        _doing.Clear();
        _done.Clear();
        var resource = ResourceList.SelectedItem as ProjectResource;
        if (resource == null || _project == null)
        {
            TodoCount.Text = DoingCount.Text = DoneCount.Text = "0";
            return;
        }

        var tasks = _project.Tasks
            .Where(t => t.ResourceIds.Contains(resource.Id) &&
                        t.Kind != TaskKind.Summary && t.Children.Count == 0)
            .OrderBy(t => t.Start);

        foreach (var task in tasks)
        {
            var activeNow = task.Start.Date <= DateTime.Today && task.Finish.Date >= DateTime.Today;
            var dueText = task.IsOverdue
                ? $"Scaduta da {-task.DaysToDue} gg"
                : task.IsDueSoon ? $"In scadenza tra {task.DaysToDue} gg" : "";

            var card = new KanbanCard
            {
                Task = task,
                Wbs = task.Wbs,
                Name = task.Name,
                KindLabel = task.Kind == TaskKind.Milestone ? "Milestone" : "Attività",
                DateText = $"{task.Start:dd MMM} → {task.Finish:dd MMM}",
                ProgressText = task.IsLate ? $"{task.Progress:0}% · in ritardo" : $"{task.Progress:0}% · {task.DisplayDuration} gg",
                DueText = dueText,
                DueBrush = task.IsOverdue ? OverdueBrush : task.IsDueSoon ? DueSoonBrush : Brushes.Transparent
            };

            if (task.IsDone) _done.Add(card);
            else if (task.Progress > 0 || activeNow) _doing.Add(card);
            else _todo.Add(card);
        }

        TodoCount.Text = _todo.Count.ToString();
        DoingCount.Text = _doing.Count.ToString();
        DoneCount.Text = _done.Count.ToString();
    }

    private void Card_Click(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if ((sender as FrameworkElement)?.DataContext is not KanbanCard card) return;
        (Window.GetWindow(this) as MainWindow)?.OpenTaskInGantt(card.Task);
    }
}
