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

    public static Project CreateConstruction()
    {
        var today = DateTime.Today;
        var project = new Project
        {
            Name = "Casa unifamiliare",
            Description = "Costruzione di una casa unifamiliare: dal rilievo alla consegna delle chiavi, con fornitori e ordini di materiale.",
            StartDate = Scheduler.AddWorkingDays(today, -15),
            HoursPerDay = 8,
            NextTaskId = 16,
            NextResourceId = 11,
            NextSupplierId = 5,
            NextOrderId = 6
        };

        project.Resources.AddRange(new[]
        {
            new ProjectResource { Id = 1, Name = "Architetto", Role = "Progettazione", Kind = ResourceKind.Work, Rate = 60, MaxUnits = 1, AccentIndex = 0 },
            new ProjectResource { Id = 2, Name = "Capocantiere", Role = "Direzione lavori", Kind = ResourceKind.Work, Rate = 45, MaxUnits = 1, AccentIndex = 1 },
            new ProjectResource { Id = 3, Name = "Muratore", Role = "Murature e finiture", Kind = ResourceKind.Work, Rate = 30, MaxUnits = 2, AccentIndex = 2 },
            new ProjectResource { Id = 4, Name = "Elettricista", Role = "Impianto elettrico", Kind = ResourceKind.Work, Rate = 38, MaxUnits = 1, AccentIndex = 3 },
            new ProjectResource { Id = 5, Name = "Idraulico", Role = "Impianto idraulico", Kind = ResourceKind.Work, Rate = 36, MaxUnits = 1, AccentIndex = 4 },
            new ProjectResource { Id = 6, Name = "Cemento", Role = "Materiale strutturale", Kind = ResourceKind.Material, Rate = 120, MaxUnits = 50, AccentIndex = 5 },
            new ProjectResource { Id = 7, Name = "Mattoni", Role = "Materiale murature", Kind = ResourceKind.Material, Rate = 2, MaxUnits = 3000, AccentIndex = 6 },
            new ProjectResource { Id = 8, Name = "Acciaio", Role = "Ferri per struttura", Kind = ResourceKind.Material, Rate = 4.5m, MaxUnits = 2000, AccentIndex = 7 },
            new ProjectResource { Id = 9, Name = "Infissi", Role = "Serramenti", Kind = ResourceKind.Material, Rate = 350, MaxUnits = 12, AccentIndex = 0 },
            new ProjectResource { Id = 10, Name = "Impianti", Role = "Fornitura impianti", Kind = ResourceKind.Material, Rate = 900, MaxUnits = 1, AccentIndex = 1 }
        });

        project.Tasks.AddRange(new[]
        {
            new ProjectTask { Id = 1, Name = "Preliminari", Kind = TaskKind.Summary, DurationDays = 5 },
            new ProjectTask { Id = 2, ParentId = 1, Name = "Rilievo e progetto", DurationDays = 4, Progress = 100, ResourceIds = { 1 } },
            new ProjectTask { Id = 3, ParentId = 1, Name = "Scavo e fondamenta", DurationDays = 5, Progress = 60, ResourceIds = { 2, 6 }, PredecessorIds = { 2 } },

            new ProjectTask { Id = 4, Name = "Struttura", Kind = TaskKind.Summary, DurationDays = 14 },
            new ProjectTask { Id = 5, ParentId = 4, Name = "Carpenteria e ferri", DurationDays = 8, Progress = 20, ResourceIds = { 2, 8 }, PredecessorIds = { 3 } },
            new ProjectTask { Id = 6, ParentId = 4, Name = "Murature", DurationDays = 6, Progress = 0, ResourceIds = { 3, 7 }, PredecessorIds = { 5 } },

            new ProjectTask { Id = 7, Name = "Impianti e chiusure", Kind = TaskKind.Summary, DurationDays = 10 },
            new ProjectTask { Id = 8, ParentId = 7, Name = "Impianto elettrico", DurationDays = 5, Progress = 0, ResourceIds = { 4, 10 }, PredecessorIds = { 6 } },
            new ProjectTask { Id = 9, ParentId = 7, Name = "Impianto idraulico", DurationDays = 4, Progress = 0, ResourceIds = { 5, 10 }, PredecessorIds = { 6 } },
            new ProjectTask { Id = 10, ParentId = 7, Name = "Infissi e serramenti", DurationDays = 4, Progress = 0, ResourceIds = { 3, 9 }, PredecessorIds = { 6 } },

            new ProjectTask { Id = 11, Name = "Finiture", Kind = TaskKind.Summary, DurationDays = 8 },
            new ProjectTask { Id = 12, ParentId = 11, Name = "Intonaco e tinteggiatura", DurationDays = 5, Progress = 0, ResourceIds = { 3 }, PredecessorIds = { 8, 9 } },
            new ProjectTask { Id = 13, ParentId = 11, Name = "Pavimenti", DurationDays = 3, Progress = 0, ResourceIds = { 3 }, PredecessorIds = { 10, 12 } },

            new ProjectTask { Id = 14, Name = "Collaudo", Kind = TaskKind.Summary, DurationDays = 2 },
            new ProjectTask { Id = 15, ParentId = 14, Name = "Consegna chiavi", Kind = TaskKind.Milestone, Progress = 0, PredecessorIds = { 13 } }
        });

        project.Suppliers.AddRange(new[]
        {
            new Supplier { Id = 1, Name = "Edilforniture Srl", Contact = "Antonio Greco", Category = "Materiali edili", DefaultLeadTimeDays = 3 },
            new Supplier { Id = 2, Name = "Acciai Lombardia", Contact = "Marta Villa", Category = "Ferri e acciai", DefaultLeadTimeDays = 10 },
            new Supplier { Id = 3, Name = "Infissi Design", Contact = "Luca Fontana", Category = "Serramenti", DefaultLeadTimeDays = 15 },
            new Supplier { Id = 4, Name = "Impianti Casa", Contact = "Sara Moretti", Category = "Impianti", DefaultLeadTimeDays = 7 }
        });

        project.Orders.AddRange(new[]
        {
            new PurchaseOrder { Id = 1, SupplierId = 1, Name = "Cemento fondamenta", OrderDate = today.AddDays(-20), LeadTimeDays = 3, Quantity = 50, UnitCost = 120, Status = OrderStatus.Delivered, ActualDeliveryDate = today.AddDays(-16), TaskIds = { 3 } },
            new PurchaseOrder { Id = 2, SupplierId = 1, Name = "Mattoni murature", OrderDate = today.AddDays(-8), LeadTimeDays = 3, Quantity = 3000, UnitCost = 2, Status = OrderStatus.Ordered, TaskIds = { 6 } },
            new PurchaseOrder { Id = 3, SupplierId = 2, Name = "Ferri per struttura", OrderDate = today.AddDays(-4), LeadTimeDays = 10, Quantity = 2000, UnitCost = 4.5m, Status = OrderStatus.Ordered, TaskIds = { 5 } },
            new PurchaseOrder { Id = 4, SupplierId = 3, Name = "Infissi e serramenti", OrderDate = today, LeadTimeDays = 15, Quantity = 12, UnitCost = 350, Status = OrderStatus.Ordered, TaskIds = { 10 } },
            new PurchaseOrder { Id = 5, SupplierId = 4, Name = "Fornitura impianti", OrderDate = today.AddDays(-2), LeadTimeDays = 7, Quantity = 1, UnitCost = 900, Status = OrderStatus.Ordered, TaskIds = { 8, 9 } }
        });

        project.Recalculate();
        foreach (var task in project.Tasks)
        {
            task.BaselineStart = task.Start;
            task.BaselineFinish = task.Finish;
        }
        project.BaselineSavedAt = today.AddDays(-7);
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
