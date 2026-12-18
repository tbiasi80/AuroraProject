using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AuroraPlan.Models;

namespace AuroraPlan.Dialogs;

public partial class TaskDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly Project _project;
    private readonly ProjectTask? _task;

    public TaskDialog(Project project, ProjectTask? task)
    {
        InitializeComponent();
        _project = project;
        _task = task;

        BuildLists();
        LoadTask();
    }

    public ProjectTask? Result { get; private set; }

    private void BuildLists()
    {
        var blocked = new HashSet<int>();
        if (_task != null)
        {
            blocked.Add(_task.Id);
            var guard = 0;
            var changed = true;
            while (changed && guard++ < 100)
            {
                changed = false;
                foreach (var t in _project.Tasks)
                {
                    if (t.ParentId != 0 && blocked.Contains(t.ParentId) && blocked.Add(t.Id))
                        changed = true;
                }
            }
        }

        var candidates = _project.Tasks
            .Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0 && !blocked.Contains(t.Id))
            .ToList();

        foreach (var task in candidates)
        {
            var label = string.IsNullOrWhiteSpace(task.Wbs) ? task.Name : $"{task.Wbs}  ·  {task.Name}";
            PredecessorPanel.Children.Add(new CheckBox
            {
                Content = label,
                Tag = task.Id,
                Margin = new Thickness(2, 4, 2, 4),
                IsChecked = _task?.PredecessorIds.Contains(task.Id) ?? false
            });
        }

        if (candidates.Count == 0)
            PredecessorPanel.Children.Add(new TextBlock
            {
                Text = "Nessun predecessore disponibile",
                FontSize = 10.5,
                Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"),
                Margin = new Thickness(2, 6, 0, 0)
            });

        foreach (var resource in _project.Resources)
        {
            var label = string.IsNullOrWhiteSpace(resource.Role)
                ? resource.Name
                : $"{resource.Name}  ·  {resource.Role}";
            ResourcePanel.Children.Add(new CheckBox
            {
                Content = label,
                Tag = resource.Id,
                Margin = new Thickness(2, 4, 2, 4),
                IsChecked = _task?.ResourceIds.Contains(resource.Id) ?? false
            });
        }

        if (_project.Resources.Count == 0)
            ResourcePanel.Children.Add(new TextBlock
            {
                Text = "Nessuna risorsa disponibile",
                FontSize = 10.5,
                Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"),
                Margin = new Thickness(2, 6, 0, 0)
            });
    }

    private void LoadTask()
    {
        if (_task == null)
        {
            TitleText.Text = "Nuova attività";
            SubtitleText.Text = "Definisci durata, dipendenze e risorse";
            NameBox.Text = "";
            DurationBox.Text = "3";
            FixedCostBox.Text = "0";
            StartBox.Text = "";
            ManualStartBox.Text = "";
            ManualFinishBox.Text = "";
            ComputedDatesHint.Text = "Lascia vuoto per il calcolo automatico delle date.";
            ProgressSlider.Value = 0;
            ProgressValue.Text = "0%";
            ActivityChip.IsChecked = true;
            NameBox.Focus();
            return;
        }

        TitleText.Text = "Modifica attività";
        SubtitleText.Text = string.IsNullOrWhiteSpace(_task.Wbs) ? "Dettagli dell'attività" : "WBS " + _task.Wbs;
        NameBox.Text = _task.Name;
        DurationBox.Text = Math.Max(0, _task.DurationDays).ToString(It);
        FixedCostBox.Text = _task.FixedCost.ToString("0.##", It);
        StartBox.Text = _task.StartNoEarlierThan?.ToString("dd/MM/yyyy", It) ?? "";
        ManualStartBox.Text = (_task.ManualStart ?? _task.Start).ToString("dd/MM/yyyy", It);
        ManualFinishBox.Text = (_task.ManualFinish ?? _task.Finish).ToString("dd/MM/yyyy", It);
        ComputedDatesHint.Text = $"Date calcolate dal piano: {_task.Start:dd/MM/yyyy} - {_task.Finish:dd/MM/yyyy}. " +
                                 "Se impostate, le date manuali hanno la precedenza.";
        ProgressSlider.Value = Math.Clamp(_task.Progress, 0, 100);
        ProgressValue.Text = $"{_task.Progress:0}%";
        NotesBox.Text = _task.Notes;

        if (_task.Kind == TaskKind.Milestone) MilestoneChip.IsChecked = true;
        else if (_task.Kind == TaskKind.Summary || _task.Children.Count > 0) SummaryChip.IsChecked = true;
        else ActivityChip.IsChecked = true;
    }

    private void MilestoneChip_Checked(object sender, RoutedEventArgs e)
    {
        if (DurationBox == null) return;
        DurationBox.Text = "0";
        DurationBox.IsEnabled = false;
    }

    private void ProgressSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ProgressValue == null) return;
        ProgressValue.Text = $"{e.NewValue:0}%";
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch
            {
                // ignored
            }
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("Il nome dell'attività è obbligatorio.");
            NameBox.Focus();
            return;
        }

        var kind = MilestoneChip.IsChecked == true
            ? TaskKind.Milestone
            : SummaryChip.IsChecked == true
                ? TaskKind.Summary
                : TaskKind.Task;

        var duration = kind == TaskKind.Milestone ? 0 : Math.Max(1, ParseInt(DurationBox.Text, 1));
        if (duration > 500)
        {
            ShowError("La durata non può superare 500 giorni.");
            return;
        }

        DateTime? notEarlier = null;
        var startText = StartBox.Text.Trim();
        if (startText.Length > 0)
        {
            if (!DateTime.TryParse(startText, It, DateTimeStyles.None, out var parsed) &&
                !DateTime.TryParse(startText, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                ShowError("La data di inizio non è valida. Usa il formato gg/mm/aaaa.");
                return;
            }
            notEarlier = parsed.Date;
        }

        var fixedCost = ParseDecimal(FixedCostBox.Text, 0);
        if (fixedCost < 0)
        {
            ShowError("Il costo fisso non può essere negativo.");
            return;
        }

        var predecessorIds = PredecessorPanel.Children
            .OfType<CheckBox>()
            .Where(c => c.IsChecked == true && c.Tag is int)
            .Select(c => (int)c.Tag!)
            .ToList();

        var resourceIds = ResourcePanel.Children
            .OfType<CheckBox>()
            .Where(c => c.IsChecked == true && c.Tag is int)
            .Select(c => (int)c.Tag!)
            .ToList();

        var manualStartText = ManualStartBox.Text.Trim();
        var manualFinishText = ManualFinishBox.Text.Trim();
        DateTime? manualStart = null;
        DateTime? manualFinish = null;
        if (manualStartText.Length > 0)
        {
            manualStart = ParseDate(manualStartText);
            if (manualStart == null) { ShowError("Inizio pianificato non valido (gg/mm/aaaa)."); ManualStartBox.Focus(); return; }
        }
        if (manualFinishText.Length > 0)
        {
            manualFinish = ParseDate(manualFinishText);
            if (manualFinish == null) { ShowError("Fine pianificata non valida (gg/mm/aaaa)."); ManualFinishBox.Focus(); return; }
        }
        if (manualStart.HasValue && manualFinish.HasValue && manualFinish.Value < manualStart.Value)
        {
            ShowError("La fine pianificata non può essere prima dell'inizio pianificato.");
            return;
        }

        Result = new ProjectTask
        {
            Name = name,
            Kind = kind,
            DurationDays = duration,
            Progress = Math.Clamp(ProgressSlider.Value, 0, 100),
            StartNoEarlierThan = notEarlier,
            ManualStart = manualStart,
            ManualFinish = manualFinish,
            FixedCost = fixedCost,
            Notes = NotesBox.Text.Trim(),
            PredecessorIds = predecessorIds,
            ResourceIds = resourceIds
        };

        if (DurationBox.IsEnabled == false && kind != TaskKind.Milestone)
        {
            // A previously selected milestone disabled the box; restore a sane value.
            Result.DurationDays = Math.Max(1, ParseInt(DurationBox.Text, 1));
        }

        DialogResult = true;
        Close();
    }

    private void ShowError(string message) => ErrorText.Text = message;

    private static DateTime? ParseDate(string value)
        => DateTime.TryParseExact(value, "dd/MM/yyyy", It, DateTimeStyles.None, out var date) ? date : null;

    private static int ParseInt(string value, int fallback)
    {
        value = (value ?? "").Trim();
        if (int.TryParse(value, NumberStyles.Integer, It, out var result)) return result;
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) return result;
        return fallback;
    }

    private static decimal ParseDecimal(string value, decimal fallback)
    {
        value = (value ?? "").Trim().Replace("€", "").Trim();
        if (decimal.TryParse(value, NumberStyles.Number, It, out var result)) return result;
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result)) return result;
        return fallback;
    }
}
