using AuroraPlan.Models;

namespace AuroraPlan.Services;

/// <summary>Blocco di testo condiviso fra anteprima FlowDocument e PDF.</summary>
public class CharterBlock
{
    public string Title { get; init; } = "";
    public List<string> Lines { get; } = new();
    public List<string[]> Table { get; } = new();
    public bool HasTable => Table.Count > 0;
}

/// <summary>Ricostruisce le 11 sezioni del template Project Charter.</summary>
public static class CharterDocumentBuilder
{
    public const string DocumentTitle = "PROJECT CHARTER";
    public const string DocumentSubtitle = "Modello standard professionale per la formalizzazione e l'avvio dei progetti";

    public static List<CharterBlock> Build(ProjectCharter c)
    {
        var blocks = new List<CharterBlock>();

        var info = new CharterBlock { Title = "1. Informazioni Generali" };
        info.Table.Add(new[] { "Nome del Progetto", c.ProjectName });
        info.Table.Add(new[] { "Codice Progetto", c.ProjectCode });
        info.Table.Add(new[] { "Sponsor del Progetto", c.Sponsor });
        info.Table.Add(new[] { "Project Manager", c.ProjectManager });
        info.Table.Add(new[] { "Data di Approvazione", c.ApprovalDate });
        info.Table.Add(new[] { "Versione", c.Version });
        blocks.Add(info);

        var business = new CharterBlock { Title = "2. Business Case (Contesto e Giustificazione)" };
        AddLabeled(business.Lines, "Descrizione", c.BusinessDescription);
        AddLabeled(business.Lines, "Allineamento Strategico", c.StrategicAlignment);
        blocks.Add(business);

        var goals = new CharterBlock { Title = "3. Obiettivi del Progetto e Criteri di Successo" };
        AddLabeled(goals.Lines, "Obiettivi (SMART)", c.Objectives);
        AddLabeled(goals.Lines, "Criteri di Successo", c.SuccessCriteria);
        blocks.Add(goals);

        var scope = new CharterBlock { Title = "4. Descrizione del Progetto e Ambito (Scope) ad Alto Livello" };
        AddLabeled(scope.Lines, "In Scope (Incluso)", c.InScope);
        AddLabeled(scope.Lines, "Out of Scope (Escluso)", c.OutScope);
        blocks.Add(scope);

        var deliverables = new CharterBlock { Title = "5. Deliverable Principali (Deliverables)" };
        Numbered(deliverables.Lines, c.Deliverables, "Nessun deliverable indicato");
        blocks.Add(deliverables);

        var risks = new CharterBlock { Title = "6. Rischi ad Alto Livello e Vincoli" };
        AddLabeled(risks.Lines, "Rischi Iniziali", c.Risks);
        AddLabeled(risks.Lines, "Vincoli", c.Constraints);
        AddLabeled(risks.Lines, "Assunzioni (Assumptions)", c.Assumptions);
        blocks.Add(risks);

        var milestones = new CharterBlock { Title = "7. Cronoprogramma e Milestone (Pietre Miliari)" };
        milestones.Table.Add(new[] { "Milestone / Evento Chiave", "Data Prevista Stimata" });
        var pairs = ProjectCharter.Pairs(c.Milestones);
        if (pairs.Count == 0) pairs.Add(("Nessuna milestone indicata", ""));
        foreach (var (name, date) in pairs) milestones.Table.Add(new[] { name, date });
        blocks.Add(milestones);

        var budget = new CharterBlock { Title = "8. Budget Stimato ad Alto Livello" };
        AddLabeled(budget.Lines, "Budget Totale Approvato", c.BudgetTotal);
        AddLabeled(budget.Lines, "Allocazione Risorse", c.BudgetAllocation);
        blocks.Add(budget);

        var stakeholders = new CharterBlock { Title = "9. Stakeholder Principali (Portatori di Interesse)" };
        AddLabeled(stakeholders.Lines, "Team di Progetto", c.Team);
        AddLabeled(stakeholders.Lines, "Clienti / Utenti Finali", c.Customers);
        AddLabeled(stakeholders.Lines, "Fornitori", c.Suppliers);
        blocks.Add(stakeholders);

        var authority = new CharterBlock { Title = "10. Autorità del Project Manager" };
        AddLabeled(authority.Lines, "Potere Decisionale", c.PmDecisionAuthority);
        AddLabeled(authority.Lines, "Gestione Risorse", c.PmResourceAuthority);
        blocks.Add(authority);

        var signatures = new CharterBlock { Title = "11. Firme e Approvazioni" };
        signatures.Lines.Add("Con la presente firma, si autorizza ufficialmente l'avvio del progetto secondo le specifiche sopra descritte.");
        signatures.Table.Add(new[] { "Ruolo", "Nome e Cognome", "Firma", "Data" });
        var signers = ProjectCharter.Pairs(c.Approvals);
        if (signers.Count == 0)
        {
            signers.Add(("Sponsor del Progetto", ""));
            signers.Add(("Project Manager", ""));
            signers.Add(("Stakeholder Chiave", ""));
        }
        foreach (var (role, values) in signers)
        {
            var parts = values.Split('|', 3);
            signatures.Table.Add(new[]
            {
                role,
                parts.Length > 0 ? parts[0].Trim() : "",
                "",
                parts.Length > 1 ? parts[1].Trim() : ""
            });
        }
        blocks.Add(signatures);

        return blocks;
    }

    private static void AddLabeled(List<string> lines, string label, string text)
    {
        var items = ProjectCharter.Lines(text);
        if (items.Count == 0)
        {
            lines.Add($"{label}: —");
            return;
        }
        lines.Add($"{label}: {items[0]}");
        for (var i = 1; i < items.Count; i++) lines.Add("    " + items[i]);
    }

    private static void Numbered(List<string> lines, string text, string empty)
    {
        var items = ProjectCharter.Lines(text);
        if (items.Count == 0)
        {
            lines.Add(empty);
            return;
        }
        for (var i = 0; i < items.Count; i++) lines.Add($"{i + 1}. {items[i]}");
    }
}
