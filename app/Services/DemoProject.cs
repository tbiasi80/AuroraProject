using AuroraPlan.Models;

namespace AuroraPlan.Services;

public static class DemoProject
{
    public static Project Create()
    {
        var today = DateTime.Today;
        var project = new Project
        {
            Name = "Lancio Aurora",
            Description = "Lancio della nuova piattaforma di gestione progetti: dal concept al rilascio.",
            StartDate = Scheduler.AddWorkingDays(today, -34),
            HoursPerDay = 8,
            NextTaskId = 20,
            NextResourceId = 7
        };

        var resources = new[]
        {
            new ProjectResource { Id = 1, Name = "Giulia Ferri", Role = "UX Researcher", Kind = ResourceKind.Work, Rate = 38, MaxUnits = 1, AccentIndex = 0 },
            new ProjectResource { Id = 2, Name = "Marco Rinaldi", Role = "Solution Architect", Kind = ResourceKind.Work, Rate = 52, MaxUnits = 1, AccentIndex = 1 },
            new ProjectResource { Id = 3, Name = "Elena Conti", Role = "Project Manager", Kind = ResourceKind.Work, Rate = 45, MaxUnits = 1, AccentIndex = 5 },
            new ProjectResource { Id = 4, Name = "Luca Bianchi", Role = "Product Designer", Kind = ResourceKind.Work, Rate = 40, MaxUnits = 1, AccentIndex = 2 },
            new ProjectResource { Id = 5, Name = "Sara Neri", Role = "Full-stack Developer", Kind = ResourceKind.Work, Rate = 42, MaxUnits = 1, AccentIndex = 3 },
            new ProjectResource { Id = 6, Name = "Licenze & strumenti", Role = "Licenze software", Kind = ResourceKind.Material, Rate = 890, MaxUnits = 1, AccentIndex = 4 }
        };
        project.Resources.AddRange(resources);

        project.Tasks.AddRange(new[]
        {
            new ProjectTask { Id = 1, Name = "Scoperta", Kind = TaskKind.Summary, DurationDays = 12 },            new ProjectTask { Id = 2, ParentId = 1, Name = "Ricerca utenti", DurationDays = 5, Progress = 100, ResourceIds = { 1 }, Notes = "Interviste a 12 utenti pilota e sintesi dei bisogni." },
            new ProjectTask { Id = 3, ParentId = 1, Name = "Analisi requisiti", DurationDays = 4, Progress = 100, ResourceIds = { 1, 3 }, PredecessorIds = { 2 } },
            new ProjectTask { Id = 4, ParentId = 1, Name = "Definizione obiettivi", DurationDays = 3, Progress = 100, ResourceIds = { 3, 2 }, PredecessorIds = { 3 } },

            new ProjectTask { Id = 5, Name = "Design", Kind = TaskKind.Summary, DurationDays = 13 },
            new ProjectTask { Id = 6, ParentId = 5, Name = "Wireframe", DurationDays = 4, Progress = 100, ResourceIds = { 4 }, PredecessorIds = { 4 } },
            new ProjectTask { Id = 7, ParentId = 5, Name = "UI Kit futuristico", DurationDays = 5, Progress = 100, ResourceIds = { 4 }, PredecessorIds = { 6 } },
            new ProjectTask { Id = 8, ParentId = 5, Name = "Prototipo interattivo", DurationDays = 4, Progress = 100, ResourceIds = { 4, 1 }, PredecessorIds = { 7 } },

            new ProjectTask { Id = 9, Name = "Sviluppo", Kind = TaskKind.Summary, DurationDays = 28 },
            new ProjectTask { Id = 10, ParentId = 9, Name = "Architettura sistema", DurationDays = 4, Progress = 100, ResourceIds = { 2, 6 }, PredecessorIds = { 4 } },
            new ProjectTask { Id = 11, ParentId = 9, Name = "Backend API", DurationDays = 9, Progress = 100, ResourceIds = { 2, 5 }, PredecessorIds = { 10 } },
            new ProjectTask { Id = 12, ParentId = 9, Name = "Interfaccia WPF", DurationDays = 10, Progress = 100, ResourceIds = { 4, 5 }, PredecessorIds = { 10 } },
            new ProjectTask { Id = 13, ParentId = 9, Name = "Integrazione", DurationDays = 5, Progress = 100, ResourceIds = { 2, 5 }, PredecessorIds = { 11, 12 } },

            new ProjectTask { Id = 14, Name = "Qualità", Kind = TaskKind.Summary, DurationDays = 8 },
            new ProjectTask { Id = 15, ParentId = 14, Name = "Test end-to-end", DurationDays = 5, Progress = 40, ResourceIds = { 1 }, PredecessorIds = { 13 } },
            new ProjectTask { Id = 16, ParentId = 14, Name = "Correzione bug", DurationDays = 3, Progress = 0, ResourceIds = { 5 }, PredecessorIds = { 15 } },

            new ProjectTask { Id = 17, Name = "Lancio", Kind = TaskKind.Summary, DurationDays = 4 },
            new ProjectTask { Id = 18, ParentId = 17, Name = "Documentazione", DurationDays = 3, Progress = 100, ResourceIds = { 3 }, PredecessorIds = { 13 } },
            new ProjectTask { Id = 19, ParentId = 17, Name = "Rilascio v1.0", Kind = TaskKind.Milestone, Progress = 0, PredecessorIds = { 16, 18 } }
        });

        project.Recalculate();
        foreach (var task in project.Tasks)
        {
            task.BaselineStart = task.Start;
            task.BaselineFinish = task.Finish;
        }
        project.BaselineSavedAt = DateTime.Today.AddDays(-14);
        return project;
    }

    public static Project CreateEmpty(string name, DateTime start)
    {
        var project = new Project
        {
            Name = string.IsNullOrWhiteSpace(name) ? "Nuovo progetto" : name.Trim(),
            StartDate = Scheduler.NextWorkingDay(start),
            NextTaskId = 1,
            NextResourceId = 1
        };
        project.Recalculate();
        return project;
    }
}
