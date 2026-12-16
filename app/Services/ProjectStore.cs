using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AuroraPlan.Models;

namespace AuroraPlan.Services;

public static class ProjectStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true
    };

    public static void Save(Project project, string path)
    {
        project.Recalculate();
        var json = JsonSerializer.Serialize(project, Options);
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }

    public static Project Load(string path)
    {
        var json = File.ReadAllText(path);
        var project = JsonSerializer.Deserialize<Project>(json, Options)
                      ?? throw new InvalidDataException("Il file non contiene un progetto valido.");

        if (project.Tasks == null) project.Tasks = new List<ProjectTask>();
        if (project.Resources == null) project.Resources = new List<ProjectResource>();
        if (project.Suppliers == null) project.Suppliers = new List<Supplier>();
        if (project.Orders == null) project.Orders = new List<PurchaseOrder>();
        if (project.HoursPerDay <= 0) project.HoursPerDay = 8;
        if (project.StartDate == default) project.StartDate = DateTime.Today;

        foreach (var task in project.Tasks)
        {
            task.PredecessorIds ??= new List<int>();
            task.ResourceIds ??= new List<int>();
            task.Name = string.IsNullOrWhiteSpace(task.Name) ? "Attività" : task.Name;
            task.Name = task.Name.Trim();
            task.DurationDays = Math.Max(0, task.DurationDays);
            task.Progress = Math.Clamp(task.Progress, 0, 100);
        }

        project.NextTaskId = Math.Max(project.NextTaskId, project.Tasks.Select(t => t.Id).DefaultIfEmpty(0).Max() + 1);
        project.NextResourceId = Math.Max(project.NextResourceId, project.Resources.Select(r => r.Id).DefaultIfEmpty(0).Max() + 1);
        project.NextSupplierId = Math.Max(project.NextSupplierId, project.Suppliers.Select(s => s.Id).DefaultIfEmpty(0).Max() + 1);
        project.NextOrderId = Math.Max(project.NextOrderId, project.Orders.Select(o => o.Id).DefaultIfEmpty(0).Max() + 1);
        foreach (var order in project.Orders) order.TaskIds ??= new List<int>();
        project.Recalculate();
        return project;
    }

    public static void ExportCsv(Project project, string path)
    {
        project.Recalculate();
        var sb = new StringBuilder();
        sb.AppendLine("WBS;Attività;Tipo;Durata (gg);Inizio;Fine;Avanzamento %;Predecessori;Costo (EUR);Risorse");
        foreach (var task in project.Tasks)
        {
            var kind = task.Kind switch
            {
                TaskKind.Summary => "Fase",
                TaskKind.Milestone => "Milestone",
                _ => "Attività"
            };
            var preds = string.Join(", ", task.PredecessorIds
                .Select(id => project.FindTask(id)?.Wbs)
                .Where(w => !string.IsNullOrEmpty(w)));
            var resources = string.Join(", ", task.ResourceIds
                .Select(id => project.FindResource(id)?.Name)
                .Where(n => !string.IsNullOrEmpty(n)));
            sb.AppendLine(string.Join(";",
                Escape(task.Wbs),
                Escape(task.Name),
                Escape(kind),
                task.DisplayDuration.ToString(CultureInfo.InvariantCulture),
                task.Start.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("it-IT")),
                task.Finish.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("it-IT")),
                task.Progress.ToString("0", CultureInfo.GetCultureInfo("it-IT")),
                Escape(preds),
                task.Cost.ToString("0.00", CultureInfo.GetCultureInfo("it-IT")),
                Escape(resources)));
        }

        sb.AppendLine();
        sb.AppendLine("Totale;;; " + project.Summary.WorkingDays + " giorni lavorativi;;;;" +
                      project.Summary.Progress.ToString("0", CultureInfo.GetCultureInfo("it-IT")) + "%;;" +
                      project.Summary.TotalCost.ToString("0.00", CultureInfo.GetCultureInfo("it-IT")) + ";");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Escape(string? value)
    {
        value ??= "";
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
