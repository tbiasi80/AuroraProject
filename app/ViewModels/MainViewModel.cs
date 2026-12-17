using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;
using AuroraPlan.ViewModels;

namespace AuroraPlan.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private Project _project;
    private string? _filePath;

    public MainViewModel()
    {
        _project = DemoProject.CreateEmpty("Nuovo progetto", DateTime.Today);
        HookProject();
        RefreshDisplay();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? ProjectReplaced;

    public Project Project => _project;
    public string? FilePath => _filePath;
    public bool IsDirty { get; private set; }

    public ObservableCollection<MilestoneItem> Milestones { get; private set; } = new();
    public ObservableCollection<UpcomingItem> Upcoming { get; private set; } = new();
    public ObservableCollection<PhaseItem> PhaseItems { get; private set; } = new();
    public ObservableCollection<ResourceLoadItem> ResourceLoads { get; private set; } = new();
    public ObservableCollection<ResourceLoadItem> ResourceRows { get; private set; } = new();
    public ObservableCollection<ResourceBudgetItem> ResourceBudgets { get; private set; } = new();
    public ObservableCollection<SupplierRowItem> SupplierRows { get; private set; } = new();
    public ObservableCollection<OrderRowItem> OrderRows { get; private set; } = new();
    public ObservableCollection<ReportPhaseItem> ReportPhases { get; private set; } = new();
    public ObservableCollection<ReportResourceItem> ReportResources { get; private set; } = new();
    public ObservableCollection<TaskRowItem> TaskRows { get; private set; } = new();

    public string ProjectName => _project.Name;
    public string ProjectDescription => string.IsNullOrWhiteSpace(_project.Description)
        ? "Pianifica attività, risorse e budget in un unico spazio di lavoro."
        : _project.Description;

    public double Progress => Math.Round(_project.Summary.Progress, 0);
    public string ProgressText => $"{Progress:0}%";
    public string StartText => _project.Summary.Start.ToString("dd MMM", It);
    public string FinishText => _project.Summary.Finish.ToString("dd MMM yyyy", It);
    public string FullFinishText => _project.Summary.Finish.ToString("dddd d MMMM yyyy", It);
    public string DateRangeText => $"{StartText} → {FinishText}";
    public string TodayText => $"OGGI · {DateTime.Today.ToString("dd MMM yyyy", It).ToUpperInvariant()}";

    public string StatusText { get; private set; } = "In corso";
    public Brush StatusBrush { get; private set; } = DisplayFactory.Brush("#22D3EE");
    public string BudgetText { get; private set; } = "€ 0";
    public string CostDetailText { get; private set; } = "";
    public string EffortText { get; private set; } = "0 h";
    public string TaskCountText { get; private set; } = "0 attività";
    public string DoneCountText { get; private set; } = "0 completate";
    public string DoneRatioText { get; private set; } = "0 / 0";
    public string LateCountText { get; private set; } = "0";
    public string CriticalCountText { get; private set; } = "0";
    public string RemainingDaysText { get; private set; } = "0 gg";
    public string ResourceCountText { get; private set; } = "0 persone";
    public string WeeksText { get; private set; } = "0 settimane";
    public string HeaderMetaText { get; private set; } = "";
    public string MilestoneCountText { get; private set; } = "0";
    public string NextDeadlineName { get; private set; } = "Nessuna scadenza";
    public string NextDeadlineText { get; private set; } = "—";
    public string CriticalShareText { get; private set; } = "0%";
    public string LateShareText { get; private set; } = "0%";
    public string AvgRateText { get; private set; } = "€ 0/h";
    public string DoneSummaryText { get; private set; } = "0 attività completate";
    public string CriticalSummaryText { get; private set; } = "0 attività a margine zero";
    public string AverageSlackText { get; private set; } = "0 gg";
    public string ResourceCostText { get; private set; } = "€ 0";
    public string ReportNarrative { get; private set; } = "";
    public string BaselineText { get; private set; } = "Nessuna baseline";
    public string BaselineDeltaText { get; private set; } = "Salva una baseline per confrontare le date";
    public string DependencyCountText { get; private set; } = "0 collegamenti";
    public string PhaseCountText { get; private set; } = "0 fasi";
    public string FileNameText => _filePath == null ? "Progetto non salvato" : System.IO.Path.GetFileName(_filePath);

    public void RefreshAll() => _project.Recalculate();

    /// <summary>Segnala modifiche ai campi del charter (non gestite dai comandi del progetto).</summary>
    public void MarkDirty()
    {
        IsDirty = true;
        OnPropertyChanged(nameof(IsDirty));
    }

    /// <summary>Quante attività andrebbero allungate per eliminare i picchi di carico.</summary>
    public int CountTasksToRebalance()
    {
        _project.Recalculate();
        return _project.Tasks.Count(t => t.HasResourceOverload && t.Kind != TaskKind.Milestone && t.DurationDays > 0);
    }

    /// <summary>
    /// Allunga le attività sovraccariche in base al rapporto carico/capacità,
    /// mantenendo invariato lo sforzo totale e lasciando che lo Scheduler rispetti le dipendenze.
    /// </summary>
    public int RedistributeLoad()
    {
        var changed = 0;
        for (var pass = 0; pass < 4; pass++)
        {
            _project.Recalculate();
            var tasks = _project.Tasks
                .Where(t => t.HasResourceOverload && t.Kind != TaskKind.Milestone && t.DurationDays > 0)
                .ToList();
            if (tasks.Count == 0) break;

            foreach (var task in tasks)
            {
                var effort = task.PlannedEffortDays > 0 ? task.PlannedEffortDays : task.DurationDays;
                task.PlannedEffortDays = effort;
                var target = (int)Math.Ceiling(effort * Math.Max(1.01, task.OverloadRatio));
                target = Math.Min(120, Math.Max(task.DurationDays + 1, target));
                if (target == task.DurationDays) continue;
                task.DurationDays = target;
                changed++;
            }
        }
        _project.Recalculate();
        if (changed > 0) MarkDirty();
        return changed;
    }

    private void HookProject()
    {
        _project.Changed += OnProjectChanged;
    }

    private void UnhookProject()
    {
        _project.Changed -= OnProjectChanged;
    }

    private void OnProjectChanged()
    {
        RefreshDisplay();
        OnPropertyChanged(string.Empty);
    }

    private void RefreshDisplay()
    {
        var summary = _project.Summary;
        var today = DateTime.Today;
        var leaves = _project.Tasks.Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0).ToList();
        var phases = _project.Tasks.Where(t => t.ParentId == 0 && (t.Kind == TaskKind.Summary || t.Children.Count > 0)).ToList();

        if (summary.LateCount > 0)
        {
            StatusText = "In ritardo";
            StatusBrush = DisplayFactory.Brush("#FBBF24");
        }
        else if (summary.TaskCount > 0 && summary.DoneCount >= summary.TaskCount)
        {
            StatusText = "Completato";
            StatusBrush = DisplayFactory.Brush("#34D399");
        }
        else
        {
            StatusText = "In corso";
            StatusBrush = DisplayFactory.Brush("#22D3EE");
        }

        BudgetText = FormatMoney(summary.TotalCost);
        CostDetailText = $"{FormatMoney(summary.ResourceCost)} risorse · {FormatMoney(summary.FixedCost)} fissi";
        EffortText = $"{summary.EffortHours.ToString("N0", It)} h";
        TaskCountText = $"{summary.TaskCount} attività";
        DoneCountText = $"{summary.DoneCount} completate";
        DoneRatioText = $"{summary.DoneCount} / {summary.TaskCount}";
        LateCountText = summary.LateCount.ToString(It);
        CriticalCountText = summary.CriticalCount.ToString(It);
        var daysLeft = Math.Max(0, (summary.Finish.Date - today).Days);
        RemainingDaysText = $"{daysLeft} gg";
        ResourceCountText = $"{summary.ResourceCount} persone";
        WeeksText = $"{Math.Max(1, Math.Ceiling(summary.WorkingDays / 5.0)):0} settimane";
        HeaderMetaText = $"{summary.TaskCount} attività · {phases.Count} fasi · {WeeksText}";
        MilestoneCountText = leaves.Count(t => t.Kind == TaskKind.Milestone).ToString(It);
        CriticalShareText = summary.TaskCount == 0 ? "0%" : $"{summary.CriticalCount * 100 / summary.TaskCount}%";
        LateShareText = summary.TaskCount == 0 ? "0%" : $"{summary.LateCount * 100 / summary.TaskCount}%";
        DoneSummaryText = $"{summary.DoneCount} completate";
        CriticalSummaryText = $"{summary.CriticalCount} attività a margine zero";
        var averageSlack = leaves.Count == 0 ? 0 : leaves.Average(t => Math.Max(0, t.SlackDays));
        AverageSlackText = $"{averageSlack:0.#} gg";
        ResourceCostText = FormatMoney(summary.ResourceCost);

        var workResources = _project.Resources.Where(r => r.Kind == ResourceKind.Work && r.Rate > 0).ToList();
        AvgRateText = workResources.Count == 0
            ? "€ 0/h"
            : FormatMoney(workResources.Average(r => r.Rate)) + "/h";

        Milestones = new ObservableCollection<MilestoneItem>(leaves
            .Where(t => t.Kind == TaskKind.Milestone)
            .OrderBy(t => t.Finish)
            .Take(4)
            .Select(t => new MilestoneItem
            {
                Name = t.Name,
                DayText = t.Finish.ToString("dd", It),
                MonthText = t.Finish.ToString("MMM", It).ToUpperInvariant().TrimEnd('.'),
                RelativeText = Relative(t.Finish),
                AccentBrush = DisplayFactory.Brush("#A78BFA")
            }));

        var upcoming = leaves
            .Where(t => !t.IsDone)
            .OrderBy(t => t.Finish)
            .Take(5)
            .ToList();
        if (upcoming.Count == 0 && leaves.Count > 0)
            upcoming = leaves.OrderByDescending(t => t.Finish).Take(3).ToList();

        Upcoming = new ObservableCollection<UpcomingItem>(upcoming.Select(t =>
        {
            var parent = _project.FindTask(t.ParentId);
            return new UpcomingItem
            {
                Name = t.Name,
                DateText = t.Finish.ToString("dd MMM", It),
                RelativeText = Relative(t.Finish),
                PhaseText = parent?.Name ?? "Progetto",
                AccentBrush = DisplayFactory.Brush("#22D3EE"),
                StatusBrush = t.IsLate
                    ? DisplayFactory.Brush("#FB7185")
                    : t.IsDone
                        ? DisplayFactory.Brush("#34D399")
                        : t.Progress > 0
                            ? DisplayFactory.Brush("#22D3EE")
                            : DisplayFactory.Brush("#869AB4")
            };
        }));

        PhaseItems = new ObservableCollection<PhaseItem>(phases.Select((p, i) => new PhaseItem
        {
            Name = p.Name,
            DatesText = $"{p.Start.ToString("dd MMM", It)} → {p.Finish.ToString("dd MMM", It)}",
            ProgressText = $"{p.Progress:0}%",
            TaskCountText = $"{CountLeaves(p)} attività",
            Progress = Math.Clamp(p.Progress, 0, 100),
            AccentBrush = DisplayFactory.Brush(Theme.ForIndex(i))
        }));

        var workLoads = _project.Resources
            .Where(r => r.Kind == ResourceKind.Work)
            .OrderByDescending(r => r.LoadPercent)
            .ToList();

        ResourceLoads = new ObservableCollection<ResourceLoadItem>(workLoads.Take(5).Select(ToLoadItem));
        ResourceRows = new ObservableCollection<ResourceLoadItem>(_project.Resources.Select(ToLoadItem));

        var totalCost = Math.Max(1m, summary.TotalCost);
        var reportSources = phases.Count > 0 ? phases : leaves;
        ReportPhases = new ObservableCollection<ReportPhaseItem>(reportSources.Select((p, i) =>
        {
            var percent = (double)(p.Cost / totalCost * 100);
            return new ReportPhaseItem
            {
                Name = p.Name,
                CostText = FormatMoney(p.Cost),
                PercentText = $"{percent:0}%",
                Percent = Math.Clamp(percent, 0, 100),
                AccentBrush = DisplayFactory.Brush(Theme.ForIndex(i))
            };
        }));

        ReportResources = new ObservableCollection<ReportResourceItem>(_project.Resources
            .Where(r => r.Cost > 0)
            .OrderByDescending(r => r.Cost)
            .Select(r => new ReportResourceItem
            {
                Name = r.Name,
                Role = r.Kind == ResourceKind.Work ? r.Role : "Materiale",
                CostText = FormatMoney(r.Cost),
                HoursText = r.Kind == ResourceKind.Work
                    ? $"{(r.AssignedDays * _project.HoursPerDay).ToString("N0", It)} h"
                    : $"{r.MaxUnits:0} unità",
                LoadPercent = Math.Clamp(r.LoadPercent, 0, 100),
                AccentBrush = DisplayFactory.Brush(Theme.ForIndex(r.AccentIndex))
            }));

        var ordered = new List<ProjectTask>();
        var seen = new HashSet<int>();
        void Walk(ProjectTask task)
        {
            if (!seen.Add(task.Id)) return;
            ordered.Add(task);
            foreach (var child in task.Children) Walk(child);
        }

        foreach (var root in _project.Tasks.Where(t => t.ParentId == 0 || _project.FindTask(t.ParentId) == null))
            Walk(root);
        foreach (var leftover in _project.Tasks) Walk(leftover);

        var rows = ordered.Select(t =>
        {
            var summary = t.Kind == TaskKind.Summary || t.Children.Count > 0;
            var milestone = t.Kind == TaskKind.Milestone;
            var predecessorNames = t.PredecessorIds
                .Select(id => _project.FindTask(id)?.Wbs)
                .Where(w => !string.IsNullOrWhiteSpace(w));
            var resourceNames = t.ResourceIds
                .Select(id => _project.FindResource(id)?.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n));
            var statusBrush = t.IsLate
                ? DisplayFactory.Brush("#FB7185")
                : t.IsDone
                    ? DisplayFactory.Brush("#34D399")
                    : t.Progress > 0
                        ? DisplayFactory.Brush("#22D3EE")
                        : DisplayFactory.Brush("#869AB4");

            return new TaskRowItem
            {
                Id = t.Id,
                Wbs = t.Wbs,
                Name = t.Name,
                KindGlyph = milestone ? "◆" : summary ? "▾" : "•",
                DurationText = milestone ? "Milestone" : $"{t.DisplayDuration} gg",
                StartText = t.Start.ToString("dd MMM", It),
                FinishText = t.Finish.ToString("dd MMM yy", It),
                PredecessorText = predecessorNames.Any() ? string.Join(", ", predecessorNames) : "—",
                ResourceText = resourceNames.Any() ? string.Join(", ", resourceNames) : "—",
                ProgressText = $"{t.Progress:0}%",
                CostText = FormatMoney(t.Cost),
                SlackText = summary ? "" : $"{Math.Max(0, t.SlackDays)} gg margine",
                Progress = Math.Clamp(t.Progress, 0, 100),
                Indent = new Thickness(10 + Math.Min(8, t.Level) * 14, 0, 0, 0),
                NameBrush = summary
                    ? DisplayFactory.Brush("#F2F8FF")
                    : DisplayFactory.Brush("#DCE7F7"),
                GlyphBrush = milestone
                    ? DisplayFactory.Brush("#A78BFA")
                    : summary
                        ? DisplayFactory.Brush("#C2D5E8")
                        : DisplayFactory.Brush(Theme.ForIndex(t.Level == 0 ? 0 : t.Level)),
                StatusBrush = statusBrush,
                IsSummary = summary,
                HasBaseline = t.HasBaseline
            };
        }).ToList();

        var roots = new List<TaskRowItem>();
        foreach (var task in ordered)
        {
            var row = rows.First(r => r.Id == task.Id);
            var parent = rows.FirstOrDefault(r => r.Id == task.ParentId && r.Id != task.Id);
            if (parent == null) roots.Add(row);
            else parent.Children.Add(row);
        }
        TaskRows = new ObservableCollection<TaskRowItem>(roots);

        DependencyCountText = $"{ordered.Where(t => t.IsLeaf).Sum(t => t.PredecessorIds.Count)} collegamenti";
        PhaseCountText = $"{phases.Count} fasi";

        if (_project.BaselineSavedAt.HasValue)
        {
            BaselineText = "Baseline · " + _project.BaselineSavedAt.Value.ToString("dd MMM yyyy", It);
            var baselineFinish = _project.Tasks
                .Where(t => t.BaselineFinish.HasValue)
                .Select(t => t.BaselineFinish!.Value)
                .DefaultIfEmpty(_project.Summary.Finish)
                .Max();
            var delta = (int)Math.Round((_project.Summary.Finish.Date - baselineFinish.Date).TotalDays);
            BaselineDeltaText = delta == 0
                ? "Confronto in linea con la baseline"
                : delta > 0
                    ? $"Fine prevista {delta} gg dopo la baseline"
                    : $"Fine prevista {-delta} gg prima della baseline";
        }
        else
        {
            BaselineText = "Nessuna baseline";
            BaselineDeltaText = "Salva una baseline per confrontare le date";
        }

        var next = leaves.Where(t => !t.IsDone).OrderBy(t => t.Finish).FirstOrDefault();
        if (next != null)
        {
            NextDeadlineName = next.Name;
            NextDeadlineText = $"{next.Finish.ToString("dd MMM", It)} · {Relative(next.Finish)}";
        }
        else
        {
            NextDeadlineName = "Nessuna scadenza aperta";
            NextDeadlineText = "Tutte le attività sono completate";
        }

        ReportNarrative =
            $"{_project.Name} è al {ProgressText} del percorso, con {summary.DoneCount} attività su {summary.TaskCount} completate. " +
            $"Il piano copre {WeeksText} e si chiude il {FullFinishText}. " +
            $"Il budget stimato è di {BudgetText}, di cui {FormatMoney(summary.ResourceCost)} per il lavoro del team e {FormatMoney(summary.FixedCost)} di costi fissi. " +
            (summary.LateCount > 0
                ? $"{summary.LateCount} attività risultano oltre la data prevista e richiedono attenzione."
                : "Nessuna attività è attualmente in ritardo.") +
            $" {summary.CriticalCount} attività si trovano sul percorso critico e determinano la data di rilascio." +
            (_project.BaselineSavedAt.HasValue
                ? $" {BaselineDeltaText} (baseline del {_project.BaselineSavedAt.Value.ToString("dd MMMM yyyy", It)})."
                : "");

        SupplierRows = new ObservableCollection<SupplierRowItem>(_project.Suppliers.Select(s =>
        {
            var orders = _project.Orders.Where(o => o.SupplierId == s.Id).ToList();
            return new SupplierRowItem
            {
                Id = s.Id,
                Name = s.Name,
                Detail = string.IsNullOrWhiteSpace(s.Contact) ? s.Category : $"{s.Contact} · {s.Category}",
                LeadText = $"{s.DefaultLeadTimeDays} gg",
                OrdersText = $"{orders.Count} ordini",
                SpendText = FormatMoney(orders.Sum(o => o.TotalCost))
            };
        }));

        OrderRows = new ObservableCollection<OrderRowItem>(_project.Orders.Select(o =>
        {
            var linked = o.TaskIds.Select(id => _project.FindTask(id)).Where(t => t != null).ToList();
            var atRisk = linked.Any(t => t!.MaterialReadyDate.HasValue && t.MaterialReadyDate!.Value.Date > t.Start.Date);
            return new OrderRowItem
            {
                Id = o.Id,
                Name = o.Name,
                SupplierName = _project.Suppliers.FirstOrDefault(s => s.Id == o.SupplierId)?.Name ?? "—",
                OrderedText = o.OrderDate.ToString("dd MMM", It),
                ExpectedText = o.ExpectedDate.ToString("dd MMM", It),
                ReadyText = o.ReadyDate.ToString("dd MMM", It),
                StatusText = o.Status switch
                {
                    OrderStatus.Delivered => "Consegnato",
                    OrderStatus.Delayed => "In ritardo",
                    _ => "Ordinato"
                },
                TotalText = FormatMoney(o.TotalCost),
                RiskText = atRisk ? "Consegna dopo l'inizio" : "OK",
                RiskBrush = atRisk ? DisplayFactory.Brush("#FB7185") : DisplayFactory.Brush("#34D399")
            };
        }));

        ResourceBudgets = new ObservableCollection<ResourceBudgetItem>(_project.Resources.Select(r =>
        {
            var percent = r.Cost > 0 ? (double)(r.SpentCost / r.Cost * 100) : 0;
            var committed = r.Cost > 0 ? (double)(r.CommittedCost / r.Cost * 100) : 0;
            return new ResourceBudgetItem
            {
                Name = r.Name,
                Role = r.Role,
                Initials = r.Initials,
                SpentText = FormatMoney(r.SpentCost),
                TotalText = FormatMoney(r.Cost),
                PercentText = $"{percent:0}%",
                Percent = percent,
                CommittedPercent = committed,
                CommittedText = FormatMoney(r.CommittedCost),
                BarBrush = DisplayFactory.Brush(percent > 100 ? "#FB7185" : percent > 80 ? "#FBBF24" : "#22D3EE")
            };
        }));

        OnPropertyChanged(string.Empty);
    }

    private ResourceLoadItem ToLoadItem(ProjectResource r)
    {
        var peak = r.PeakLoad * 100;
        var load = Math.Clamp(peak, 0, 100);
        return new ResourceLoadItem
        {
            Id = r.Id,
            Name = r.Name,
            Role = string.IsNullOrWhiteSpace(r.Role) ? "—" : r.Role,
            Initials = r.Initials,
            KindLabel = r.KindLabel,
            RateText = r.Kind == ResourceKind.Work
                ? $"{FormatMoney(r.Rate)}/h"
                : $"{FormatMoney(r.Rate)}/unità",
            LoadText = $"{peak:0}%",
            TasksText = $"{r.AssignedTaskCount} {(r.AssignedTaskCount == 1 ? "attività" : "attività")}",
            CostText = FormatMoney(r.Cost),
            LoadPercent = load,
            AccentBrush = DisplayFactory.ResourceBrush(r),
            AvatarBrush = DisplayFactory.ResourceGradient(r)
        };
    }

    private int CountLeaves(ProjectTask task)
    {
        if (task.Children.Count == 0) return task.Kind == TaskKind.Summary ? 0 : 1;
        return task.Children.Sum(t => CountLeaves(t));
    }

    private static string Relative(DateTime date)
    {
        var days = (date.Date - DateTime.Today).Days;
        if (days == 0) return "oggi";
        if (days == 1) return "domani";
        if (days > 1) return $"tra {days} gg";
        if (days == -1) return "ieri";
        return $"{-days} gg fa";
    }

    public static string FormatMoney(decimal value) => "€ " + value.ToString("N0", It);

    // ---------------- Project commands ----------------

    public void NewProject(string name, DateTime start)
    {
        SetProject(DemoProject.CreateEmpty(name, start), null);
        IsDirty = false;
    }

    public void OpenProject(string path)
    {
        var project = ProjectStore.Load(path);
        SetProject(project, path);
        IsDirty = false;
    }

    public void SaveProject(string path)
    {
        ProjectStore.Save(_project, path);
        _filePath = path;
        IsDirty = false;
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(FileNameText));
        OnPropertyChanged(nameof(IsDirty));
    }

    public void ExportCsv(string path) => ProjectStore.ExportCsv(_project, path);

    public void SaveBaseline()
    {
        foreach (var task in _project.Tasks)
        {
            task.BaselineStart = task.Start;
            task.BaselineFinish = task.Finish;
        }
        _project.BaselineSavedAt = DateTime.Now;
        IsDirty = true;
        _project.Recalculate();
        OnPropertyChanged(nameof(IsDirty));
    }

    public void UpdateProjectSettings(string name, string description, DateTime startDate, double hoursPerDay)
    {
        _project.Name = string.IsNullOrWhiteSpace(name) ? _project.Name : name.Trim();
        _project.Description = description.Trim();
        _project.StartDate = startDate.Date;
        _project.HoursPerDay = Math.Clamp(hoursPerDay, 1, 24);
        Touch();
        OnPropertyChanged(nameof(ProjectName));
        OnPropertyChanged(nameof(ProjectDescription));
        OnPropertyChanged(nameof(FileNameText));
    }

    private void SetProject(Project project, string? path)
    {
        UnhookProject();
        _project = project;
        _filePath = path;
        HookProject();
        _project.Recalculate();
        RefreshDisplay();
        OnPropertyChanged(string.Empty);
        ProjectReplaced?.Invoke();
    }

    public void Touch()
    {
        IsDirty = true;
        _project.Recalculate();
        OnPropertyChanged(nameof(IsDirty));
    }

    public ProjectTask AddTask(ProjectTask draft, ProjectTask? after)
    {
        draft.Id = _project.NextTaskId++;
        draft.PlannedEffortDays = draft.Kind == TaskKind.Milestone ? 0 : draft.DurationDays;
        draft.ParentId = after == null
            ? 0
            : after.Kind == TaskKind.Summary || after.Children.Count > 0
                ? after.Id
                : after.ParentId;

        var index = after == null ? _project.Tasks.Count : _project.Tasks.IndexOf(after) + 1;
        _project.Tasks.Insert(Math.Clamp(index, 0, _project.Tasks.Count), draft);
        Touch();
        return draft;
    }

    public void UpdateTask(ProjectTask existing, ProjectTask draft)
    {
        if (draft.Kind != TaskKind.Summary && existing.Children.Count > 0)
        {
            foreach (var child in existing.Children.ToList())
                child.ParentId = existing.ParentId;
        }

        existing.Name = draft.Name;
        existing.Kind = draft.Kind;
        existing.DurationDays = draft.Kind == TaskKind.Milestone ? 0 : Math.Max(1, draft.DurationDays);
        existing.PlannedEffortDays = existing.Kind == TaskKind.Milestone ? 0 : existing.DurationDays;
        existing.Progress = draft.Progress;
        existing.StartNoEarlierThan = draft.StartNoEarlierThan;
        existing.ManualStart = draft.ManualStart;
        existing.ManualFinish = draft.ManualFinish;
        existing.FixedCost = draft.FixedCost;
        existing.Notes = draft.Notes;
        existing.PredecessorIds = draft.PredecessorIds
            .Where(id => id != existing.Id && _project.FindTask(id) != null)
            .Distinct()
            .ToList();
        RemoveDependencyCycles(existing);
        existing.ResourceIds = draft.ResourceIds.Distinct().Where(id => _project.FindResource(id) != null).ToList();
        Touch();
    }

    private void RemoveDependencyCycles(ProjectTask task)
    {
        var visited = new HashSet<int>();
        bool DependsOn(int taskId, int target)
        {
            if (taskId == target) return true;
            if (!visited.Add(taskId)) return false;
            var current = _project.FindTask(taskId);
            if (current == null) return false;
            return current.PredecessorIds.Any(pid => DependsOn(pid, target));
        }

        task.PredecessorIds.RemoveAll(pid => DependsOn(pid, task.Id));
    }

    public int DeleteTask(ProjectTask task)
    {
        var ids = new HashSet<int> { task.Id };
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var t in _project.Tasks)
            {
                if (t.ParentId != 0 && ids.Contains(t.ParentId) && ids.Add(t.Id)) changed = true;
            }
        }

        foreach (var t in _project.Tasks)
            t.PredecessorIds.RemoveAll(ids.Contains);

        _project.Tasks.RemoveAll(t => ids.Contains(t.Id));
        Touch();
        return ids.Count;
    }

    public bool IndentTask(ProjectTask task)
    {
        var siblings = _project.Tasks.Where(t => t.ParentId == task.ParentId).ToList();
        var index = siblings.IndexOf(task);
        if (index <= 0) return false;
        var previous = siblings[index - 1];
        if (previous.Kind == TaskKind.Milestone) return false;
        if (previous.Kind != TaskKind.Summary) previous.Kind = TaskKind.Summary;
        task.ParentId = previous.Id;
        Touch();
        return true;
    }

    public bool OutdentTask(ProjectTask task)
    {
        if (task.ParentId == 0) return false;
        var parent = _project.FindTask(task.ParentId);
        if (parent == null) return false;
        task.ParentId = parent.ParentId;
        _project.Tasks.Remove(task);
        var last = _project.Tasks
            .Select((t, i) => new { t, i })
            .Where(x => IsInSubtree(x.t, parent.Id))
            .Select(x => x.i)
            .DefaultIfEmpty(_project.Tasks.IndexOf(parent))
            .Max();
        _project.Tasks.Insert(Math.Clamp(last + 1, 0, _project.Tasks.Count), task);
        Touch();
        return true;
    }

    private bool IsInSubtree(ProjectTask task, int rootId)
    {
        var current = task;
        var guard = 0;
        while (current != null && guard++ < 100)
        {
            if (current.Id == rootId) return true;
            current = _project.FindTask(current.ParentId);
        }
        return false;
    }

    public ProjectResource AddResource(ProjectResource draft)
    {
        draft.Id = _project.NextResourceId++;
        if (draft.AccentIndex < 0) draft.AccentIndex = _project.Resources.Count;
        _project.Resources.Add(draft);
        Touch();
        return draft;
    }

    public void UpdateResource(ProjectResource existing, ProjectResource draft)
    {
        existing.Name = draft.Name;
        existing.Role = draft.Role;
        existing.Kind = draft.Kind;
        existing.Rate = draft.Rate;
        existing.MaxUnits = draft.MaxUnits;
        Touch();
    }

    public void DeleteResource(ProjectResource resource)
    {
        foreach (var task in _project.Tasks)
            task.ResourceIds.Remove(resource.Id);
        _project.Resources.Remove(resource);
        Touch();
    }

    public Supplier AddSupplier(Supplier draft)
    {
        draft.Id = _project.NextSupplierId++;
        _project.Suppliers.Add(draft);
        Touch();
        return draft;
    }

    public void UpdateSupplier(Supplier existing, Supplier draft)
    {
        existing.Name = draft.Name;
        existing.Contact = draft.Contact;
        existing.Category = draft.Category;
        existing.DefaultLeadTimeDays = draft.DefaultLeadTimeDays;
        existing.Notes = draft.Notes;
        Touch();
    }

    public void DeleteSupplier(Supplier supplier)
    {
        _project.Suppliers.Remove(supplier);
        foreach (var order in _project.Orders.Where(o => o.SupplierId == supplier.Id))
            order.SupplierId = 0;
        Touch();
    }

    public PurchaseOrder AddOrder(PurchaseOrder draft)
    {
        draft.Id = _project.NextOrderId++;
        _project.Orders.Add(draft);
        Touch();
        return draft;
    }

    public void UpdateOrder(PurchaseOrder existing, PurchaseOrder draft)
    {
        existing.Name = draft.Name;
        existing.SupplierId = draft.SupplierId;
        existing.OrderDate = draft.OrderDate;
        existing.LeadTimeDays = draft.LeadTimeDays;
        existing.Quantity = draft.Quantity;
        existing.UnitCost = draft.UnitCost;
        existing.Status = draft.Status;
        existing.ActualDeliveryDate = draft.ActualDeliveryDate;
        existing.TaskIds = draft.TaskIds.Distinct().Where(id => _project.FindTask(id) != null).ToList();
        existing.Notes = draft.Notes;
        Touch();
    }

    public void DeleteOrder(PurchaseOrder order)
    {
        _project.Orders.Remove(order);
        Touch();
    }

    public TaskRowItem? FindTaskRow(int id)
    {
        TaskRowItem? Walk(IEnumerable<TaskRowItem> items)
        {
            foreach (var item in items)
            {
                if (item.Id == id) return item;
                var found = Walk(item.Children);
                if (found != null) return found;
            }
            return null;
        }
        return Walk(TaskRows);
    }

    public ProjectTask? SearchTask(string query)
    {
        query = query.Trim();
        if (query.Length == 0) return null;
        return _project.Tasks.FirstOrDefault(t =>
            t.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            t.Wbs.StartsWith(query, StringComparison.OrdinalIgnoreCase));
    }

    public void OnPropertyChanged(string? name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}



