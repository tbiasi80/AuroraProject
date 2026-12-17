using System.Text.Json.Serialization;

namespace AuroraPlan.Models;

public enum TaskKind
{
    Task,
    Summary,
    Milestone
}

public enum ResourceKind
{
    Work,
    Material
}

public class ProjectTask
{
    public int Id { get; set; }
    public int ParentId { get; set; }
    public string Name { get; set; } = "";
    public TaskKind Kind { get; set; } = TaskKind.Task;
    public int DurationDays { get; set; } = 2;
    public double PlannedEffortDays { get; set; } = 0; // 0 = uguale a DurationDays
    public double Progress { get; set; }
    public DateTime? StartNoEarlierThan { get; set; }
    public DateTime? ManualStart { get; set; }
    public DateTime? ManualFinish { get; set; }
    public DateTime? BaselineStart { get; set; }
    public DateTime? BaselineFinish { get; set; }
    public decimal FixedCost { get; set; }
    public string Notes { get; set; } = "";
    public List<int> PredecessorIds { get; set; } = new();
    public List<int> ResourceIds { get; set; } = new();

    [JsonIgnore] public string Wbs { get; set; } = "";
    [JsonIgnore] public int Level { get; set; }
    [JsonIgnore] public DateTime Start { get; set; }
    [JsonIgnore] public DateTime Finish { get; set; }
    [JsonIgnore] public DateTime LateStart { get; set; }
    [JsonIgnore] public DateTime LateFinish { get; set; }
    [JsonIgnore] public bool IsCritical { get; set; }
    [JsonIgnore] public int SlackDays { get; set; }
    [JsonIgnore] public decimal Cost { get; set; }
    [JsonIgnore] public decimal EffortHours { get; set; }
    [JsonIgnore] public List<ProjectTask> Children { get; } = new();

    [JsonIgnore] public bool IsLeaf => Kind != TaskKind.Summary;
    [JsonIgnore] public bool IsDone => Progress >= 99.9;
    [JsonIgnore] public bool IsLate => IsLeaf && !IsDone && Finish.Date < DateTime.Today;
    [JsonIgnore] public int DisplayDuration => Kind == TaskKind.Milestone ? 0 : DurationDays;
    [JsonIgnore] public bool HasResourceOverload { get; set; }
    [JsonIgnore] public double OverloadRatio { get; set; }
    [JsonIgnore] public bool IsDueSoon { get; set; }
    [JsonIgnore] public bool IsOverdue { get; set; }
    [JsonIgnore] public int DaysToDue { get; set; }
    [JsonIgnore] public string OverloadInfo { get; set; } = "";
    [JsonIgnore] public string MaterialRiskInfo { get; set; } = "";
    [JsonIgnore] public DateTime? MaterialReadyDate { get; set; }
    [JsonIgnore] public bool HasBaseline => BaselineStart.HasValue && BaselineFinish.HasValue;
}

public enum OrderStatus
{
    Ordered,
    Delivered,
    Delayed
}

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Category { get; set; } = "";
    public int DefaultLeadTimeDays { get; set; } = 5;
    public string Notes { get; set; } = "";
}

public class PurchaseOrder
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public string Name { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public int LeadTimeDays { get; set; } = 5;
    public double Quantity { get; set; } = 1;
    public decimal UnitCost { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Ordered;
    public DateTime? ActualDeliveryDate { get; set; }
    public List<int> TaskIds { get; set; } = new();
    public string Notes { get; set; } = "";

    [JsonIgnore] public DateTime ExpectedDate { get; set; }
    [JsonIgnore] public DateTime ReadyDate => ActualDeliveryDate ?? ExpectedDate;
    [JsonIgnore] public decimal TotalCost => UnitCost * (decimal)Math.Max(1, Quantity);
}

public class ResourceUnavailability
{
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today;
    public double Units { get; set; }   // 0 = assente, 0.5 = part-time
}

public class ResourceLoadDay
{
    public DateTime Date { get; set; }
    public double Load { get; set; }      // ore allocate nella giornata
    public double Capacity { get; set; }  // ore disponibili (già al 70%)
    public double[] Hours { get; set; } = Array.Empty<double>(); // occupazione per fascia oraria

    [JsonIgnore] public double Ratio => Capacity > 0 ? Load / Capacity : (Load > 0 ? 9 : 0);
    [JsonIgnore] public bool IsOverload => Load > Capacity + 0.01;
    [JsonIgnore] public string CausedBy { get; set; } = "";
}

public class ProjectResource
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public ResourceKind Kind { get; set; } = ResourceKind.Work;
    public decimal Rate { get; set; }
    public double MaxUnits { get; set; } = 1;
    public int AccentIndex { get; set; }
    public List<ResourceUnavailability> Unavailability { get; set; } = new();

    [JsonIgnore] public List<ResourceLoadDay> LoadSeries { get; set; } = new();
    [JsonIgnore] public int OverloadDays { get; set; }
    [JsonIgnore] public double PeakLoad { get; set; }
    [JsonIgnore] public double UtilizationPercent { get; set; }
    [JsonIgnore] public double TotalCapacityHours { get; set; }
    [JsonIgnore] public double TotalLoadHours { get; set; }
    [JsonIgnore] public decimal SpentCost { get; set; }
    [JsonIgnore] public decimal CommittedCost { get; set; }

    [JsonIgnore] public int AssignedTaskCount { get; set; }
    [JsonIgnore] public double LoadPercent { get; set; }
    [JsonIgnore] public decimal Cost { get; set; }
    [JsonIgnore] public double AssignedDays { get; set; }

    [JsonIgnore]
    public string Initials
    {
        get
        {
            var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
            return (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
        }
    }

    [JsonIgnore] public string KindLabel => Kind == ResourceKind.Work ? "Persona" : "Materiale";
    [JsonIgnore] public string RateLabel => Kind == ResourceKind.Work ? "€/ora" : "€/unità";
}

public class ScheduleSummary
{
    public DateTime Start { get; set; } = DateTime.Today;
    public DateTime Finish { get; set; } = DateTime.Today;
    public double Progress { get; set; }
    public decimal TotalCost { get; set; }
    public decimal ResourceCost { get; set; }
    public decimal FixedCost { get; set; }
    public decimal EffortHours { get; set; }
    public int TaskCount { get; set; }
    public int DoneCount { get; set; }
    public int LateCount { get; set; }
    public int CriticalCount { get; set; }
    public int WorkingDays { get; set; }
    public int ResourceCount { get; set; }
}

public class Project
{
    private ProjectCharter _charter = new();

    public Project()
    {
        _charter.Changed += OnCharterChanged;
    }

    private void OnCharterChanged() => Changed?.Invoke();

    public ProjectCharter Charter
    {
        get => _charter;
        set
        {
            if (ReferenceEquals(_charter, value)) return;
            _charter.Changed -= OnCharterChanged;
            _charter = value ?? new ProjectCharter();
            _charter.Changed += OnCharterChanged;
        }
    }

    public string Name { get; set; } = "Nuovo progetto";
    public string Description { get; set; } = "";
    public DateTime StartDate { get; set; } = DateTime.Today;
    public double HoursPerDay { get; set; } = 8;
    public DateTime? BaselineSavedAt { get; set; }
    public List<ProjectTask> Tasks { get; set; } = new();
    public List<ProjectResource> Resources { get; set; } = new();
    public List<Supplier> Suppliers { get; set; } = new();
    public List<PurchaseOrder> Orders { get; set; } = new();
    public int NextTaskId { get; set; } = 1;
    public int NextResourceId { get; set; } = 1;
    public int NextSupplierId { get; set; } = 1;
    public int NextOrderId { get; set; } = 1;

    [JsonIgnore] public ScheduleSummary Summary { get; set; } = new();
    public event Action? Changed;

    public void Recalculate()
    {
        Scheduler.Compute(this);
        Changed?.Invoke();
    }

    public ProjectTask? FindTask(int id) => Tasks.FirstOrDefault(t => t.Id == id);
    public ProjectResource? FindResource(int id) => Resources.FirstOrDefault(r => r.Id == id);

    public void RaiseChanged() => Changed?.Invoke();
}

public static class Theme
{
    public static readonly string[] AccentHex =
    {
        "#22D3EE", "#A78BFA", "#34D399", "#FBBF24", "#FB7185", "#60A5FA", "#F472B6", "#2DD4BF"
    };

    public static string ForIndex(int index) => AccentHex[Math.Abs(index) % AccentHex.Length];
}
