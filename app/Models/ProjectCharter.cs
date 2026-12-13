using System.Globalization;
using System.Text.Json.Serialization;

namespace AuroraPlan.Models;

/// <summary>
/// Contenuto del Project Charter, salvato insieme al progetto nel file .aplan.
/// I campi multilista usano una riga per elemento (oppure "Nome | Data" per le milestone).
/// </summary>
public class ProjectCharter
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public event Action? Changed;

    private string _projectName = "";
    private string _projectCode = "";
    private string _sponsor = "";
    private string _projectManager = "";
    private string _approvalDate = "";
    private string _version = "1.0";
    private string _businessDescription = "";
    private string _strategicAlignment = "";
    private string _objectives = "";
    private string _successCriteria = "";
    private string _inScope = "";
    private string _outScope = "";
    private string _deliverables = "";
    private string _risks = "";
    private string _constraints = "";
    private string _assumptions = "";
    private string _milestones = "";
    private string _budgetTotal = "";
    private string _budgetAllocation = "";
    private string _team = "";
    private string _customers = "";
    private string _suppliers = "";
    private string _pmDecisionAuthority = "";
    private string _pmResourceAuthority = "";
    private string _approvals = "";

    private void Set(ref string field, string value)
    {
        value ??= "";
        if (string.Equals(field, value, StringComparison.Ordinal)) return;
        field = value;
        Changed?.Invoke();
    }

    public string ProjectName { get => _projectName; set => Set(ref _projectName, value); }
    public string ProjectCode { get => _projectCode; set => Set(ref _projectCode, value); }
    public string Sponsor { get => _sponsor; set => Set(ref _sponsor, value); }
    public string ProjectManager { get => _projectManager; set => Set(ref _projectManager, value); }
    public string ApprovalDate { get => _approvalDate; set => Set(ref _approvalDate, value); }
    public string Version { get => _version; set => Set(ref _version, value); }
    public string BusinessDescription { get => _businessDescription; set => Set(ref _businessDescription, value); }
    public string StrategicAlignment { get => _strategicAlignment; set => Set(ref _strategicAlignment, value); }
    public string Objectives { get => _objectives; set => Set(ref _objectives, value); }
    public string SuccessCriteria { get => _successCriteria; set => Set(ref _successCriteria, value); }
    public string InScope { get => _inScope; set => Set(ref _inScope, value); }
    public string OutScope { get => _outScope; set => Set(ref _outScope, value); }
    public string Deliverables { get => _deliverables; set => Set(ref _deliverables, value); }
    public string Risks { get => _risks; set => Set(ref _risks, value); }
    public string Constraints { get => _constraints; set => Set(ref _constraints, value); }
    public string Assumptions { get => _assumptions; set => Set(ref _assumptions, value); }
    public string Milestones { get => _milestones; set => Set(ref _milestones, value); }
    public string BudgetTotal { get => _budgetTotal; set => Set(ref _budgetTotal, value); }
    public string BudgetAllocation { get => _budgetAllocation; set => Set(ref _budgetAllocation, value); }
    public string Team { get => _team; set => Set(ref _team, value); }
    public string Customers { get => _customers; set => Set(ref _customers, value); }
    public string Suppliers { get => _suppliers; set => Set(ref _suppliers, value); }
    public string PmDecisionAuthority { get => _pmDecisionAuthority; set => Set(ref _pmDecisionAuthority, value); }
    public string PmResourceAuthority { get => _pmResourceAuthority; set => Set(ref _pmResourceAuthority, value); }
    public string Approvals { get => _approvals; set => Set(ref _approvals, value); }

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(ProjectName) ? "Progetto senza nome" : ProjectName;

    /// <summary>Compila i campi derivati dal progetto aperto.</summary>
    public void FillFromProject(Project project)
    {
        ProjectName = project.Name;
        BusinessDescription = project.Description;
        ApprovalDate = DateTime.Today.ToString("dd/MM/yyyy", It);
        Version = string.IsNullOrWhiteSpace(Version) ? "1.0" : Version;
        BudgetTotal = project.Summary.TotalCost.ToString("C2", It);

        var milestones = project.Tasks
            .Where(t => t.Kind == TaskKind.Milestone)
            .Select(t => $"{t.Name} | {t.Finish:dd/MM/yyyy}");
        Milestones = string.Join("\n", milestones);

        var phases = project.Tasks
            .Where(t => t.ParentId == 0 && (t.Kind == TaskKind.Summary || t.Children.Count > 0))
            .Select(t => t.Name);
        Deliverables = string.Join("\n", phases);

        var resources = project.Resources.Take(8).Select(r => $"{r.Name} — {r.Role}");
        Team = string.Join("\n", resources);

        if (string.IsNullOrWhiteSpace(ProjectCode))
            ProjectCode = "AP-" + DateTime.Today.Year;
    }

    public static List<string> Lines(string text) => text
        .Replace("\r\n", "\n")
        .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToList();

    public static List<(string A, string B)> Pairs(string text) => Lines(text)
        .Select(line =>
        {
            var parts = line.Split('|', 2);
            return parts.Length == 2 ? (parts[0].Trim(), parts[1].Trim()) : (line, "");
        })
        .ToList();
}
