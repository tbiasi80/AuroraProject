using System.Globalization;

namespace AuroraPlan.Models;

public static class Scheduler
{
    public const int WorkStartHour = 8;
    public const int WorkEndHour = 18;
    public const int LunchStartHour = 13;
    public const int LunchEndHour = 14;
    public const double CapacityFactor = 0.70;
    public const int DueSoonDays = 7;

    public static bool IsWorkingDay(DateTime d) => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday;

    public static readonly int[] HourSlots = Enumerable.Range(WorkStartHour, WorkEndHour - WorkStartHour)
        .Where(h => h < LunchStartHour || h >= LunchEndHour).ToArray();

    public static DateTime NextWorkingDay(DateTime d)
    {
        d = d.Date;
        while (!IsWorkingDay(d)) d = d.AddDays(1);
        return d;
    }

    public static DateTime AddWorkingDays(DateTime start, int days)
    {
        var d = NextWorkingDay(start);
        if (days >= 0)
        {
            for (var i = 0; i < days; i++) d = NextWorkingDay(d.AddDays(1));
            return d;
        }

        for (var i = 0; i < -days; i++)
        {
            do
            {
                d = d.AddDays(-1);
            } while (!IsWorkingDay(d));
        }
        return d;
    }

    public static int WorkingIndex(DateTime start, DateTime date)
    {
        start = NextWorkingDay(start);
        date = date.Date;
        if (date <= start) return 0;
        var n = 0;
        for (var d = start; d < date; d = d.AddDays(1))
            if (IsWorkingDay(d)) n++;
        return n;
    }

    public static int WorkingDaysInclusive(DateTime start, DateTime finish)
    {
        if (finish < start) return 0;
        var n = 0;
        for (var d = start.Date; d <= finish.Date; d = d.AddDays(1))
            if (IsWorkingDay(d)) n++;
        return n;
    }

    private static int EffectiveDuration(ProjectTask task)
    {
        if (task.Kind == TaskKind.Milestone) return 0;
        if (task.ManualStart.HasValue && task.ManualFinish.HasValue)
            return Math.Max(1, WorkingDaysInclusive(NextWorkingDay(task.ManualStart.Value),
                NextWorkingDay(task.ManualFinish.Value)));
        return Math.Max(1, task.DurationDays);
    }

    public static void Compute(Project project)
    {
        var start = NextWorkingDay(project.StartDate);
        project.StartDate = start;

        foreach (var resource in project.Resources)
        {
            resource.AssignedTaskCount = 0;
            resource.AssignedDays = 0;
            resource.LoadPercent = 0;
            resource.Cost = 0;
            resource.SpentCost = 0;
            resource.CommittedCost = 0;
            resource.LoadSeries = new();
            resource.OverloadDays = 0;
            resource.PeakLoad = 0;
            resource.UtilizationPercent = 0;
            resource.TotalCapacityHours = 0;
            resource.TotalLoadHours = 0;
        }

        // Build the hierarchy.
        var byId = project.Tasks.ToDictionary(t => t.Id);
        foreach (var task in project.Tasks)
        {
            task.Children.Clear();
            task.Wbs = "";
            task.Level = 0;
            task.IsCritical = false;
            task.SlackDays = 0;
            task.Cost = 0;
            task.EffortHours = 0;
            task.HasResourceOverload = false;
            task.OverloadRatio = 0;
            task.IsDueSoon = false;
            task.IsOverdue = false;
            task.DaysToDue = 9999;
            task.OverloadInfo = "";
            task.MaterialRiskInfo = "";
            task.MaterialReadyDate = null;
        }

        foreach (var task in project.Tasks)
        {
            if (task.ParentId != 0 && byId.TryGetValue(task.ParentId, out var parent) && parent != task)
                parent.Children.Add(task);
        }

        var roots = project.Tasks.Where(t => t.ParentId == 0 || !byId.ContainsKey(t.ParentId)).ToList();
        var counter = 0;
        foreach (var root in roots)
        {
            counter++;
            AssignWbs(root, counter.ToString(CultureInfo.InvariantCulture), 0, new HashSet<int>());
        }

        bool IsSummary(ProjectTask t) => t.Kind == TaskKind.Summary || t.Children.Count > 0;
        var leaves = project.Tasks.Where(t => !IsSummary(t)).ToList();
        var summaries = project.Tasks.Where(IsSummary).ToList();

        var leafIds = leaves.Select(t => t.Id).ToHashSet();
        foreach (var task in leaves)
            task.PredecessorIds = task.PredecessorIds.Where(leafIds.Contains).Distinct().ToList();

        // Topological order over leaf tasks.
        var indegree = leaves.ToDictionary(t => t.Id, t => 0);
        var successors = leaves.ToDictionary(t => t.Id, _ => new List<ProjectTask>());
        foreach (var task in leaves)
        {
            foreach (var predId in task.PredecessorIds)
            {
                if (byId.TryGetValue(predId, out var pred) && leafIds.Contains(predId))
                {
                    indegree[task.Id]++;
                    successors[predId].Add(task);
                }
            }
        }

        var ready = new Queue<ProjectTask>(leaves.Where(t => indegree[t.Id] == 0));
        var order = new List<ProjectTask>();
        while (ready.Count > 0)
        {
            var task = ready.Dequeue();
            order.Add(task);
            foreach (var next in successors[task.Id])
            {
                if (--indegree[next.Id] == 0) ready.Enqueue(next);
            }
        }

        foreach (var leftover in leaves.Where(t => order.All(o => o.Id != t.Id)))
            order.Add(leftover);

        var startIndex = new Dictionary<int, int>();
        var finishIndex = new Dictionary<int, int>();

        foreach (var task in order)
        {
            var early = 0;
            foreach (var predId in task.PredecessorIds)
            {
                if (finishIndex.TryGetValue(predId, out var predFinish))
                    early = Math.Max(early, predFinish + 1);
            }

            if (task.StartNoEarlierThan.HasValue)
                early = Math.Max(early, WorkingIndex(start, NextWorkingDay(task.StartNoEarlierThan.Value)));
            if (task.ManualStart.HasValue)
                early = WorkingIndex(start, NextWorkingDay(task.ManualStart.Value));

            var duration = EffectiveDuration(task);
            task.DurationDays = task.Kind == TaskKind.Milestone ? 0 : duration;
            startIndex[task.Id] = early;
            finishIndex[task.Id] = early + Math.Max(0, duration - 1);
        }

        var endIndex = finishIndex.Count == 0 ? 0 : finishIndex.Values.Max();
        var lateFinish = leaves.ToDictionary(t => t.Id, _ => endIndex);

        for (var i = order.Count - 1; i >= 0; i--)
        {
            var task = order[i];
            var duration = EffectiveDuration(task);
            var lf = lateFinish[task.Id];
            var ls = lf - Math.Max(0, duration - 1);
            lateFinish[task.Id] = lf;
            foreach (var predId in task.PredecessorIds)
            {
                if (lateFinish.ContainsKey(predId))
                    lateFinish[predId] = Math.Min(lateFinish[predId], ls - 1);
            }
        }

        decimal totalResourceCost = 0;
        decimal totalFixedCost = 0;
        decimal totalEffort = 0;
        double progressWeight = 0;
        double progressSum = 0;
        var done = 0;
        var late = 0;
        var critical = 0;

        foreach (var task in leaves)
        {
            var si = startIndex.TryGetValue(task.Id, out var s) ? s : 0;
            var fi = finishIndex.TryGetValue(task.Id, out var f) ? f : si;
            var duration = EffectiveDuration(task);
            var effortDays = task.PlannedEffortDays > 0 ? task.PlannedEffortDays : duration;
            task.Start = AddWorkingDays(start, si);
            task.Finish = AddWorkingDays(start, fi);
            task.SlackDays = lateFinish.TryGetValue(task.Id, out var lf) ? lf - Math.Max(0, duration - 1) - si : 0;
            if (task.SlackDays < 0) task.SlackDays = 0;
            // PERT late dates: the latest a task can start/finish without moving the project end.
            task.LateStart = AddWorkingDays(start, si + task.SlackDays);
            task.LateFinish = AddWorkingDays(start, fi + task.SlackDays);
            task.IsCritical = task.SlackDays <= 0;
            if (task.IsCritical) critical++;

            task.Progress = Math.Clamp(task.Progress, 0, 100);
            task.DaysToDue = (task.Finish.Date - DateTime.Today).Days;
            task.IsOverdue = !task.IsDone && task.DaysToDue < 0;
            task.IsDueSoon = !task.IsDone && task.DaysToDue >= 0 && task.DaysToDue <= DueSoonDays;
            var cost = task.FixedCost;
            totalFixedCost += task.FixedCost;
            foreach (var resourceId in task.ResourceIds.Distinct())
            {
                var resource = project.Resources.FirstOrDefault(r => r.Id == resourceId);
                if (resource == null) continue;
                if (resource.Kind == ResourceKind.Work)
                {
                    var resourceCost = (decimal)effortDays * (decimal)project.HoursPerDay * resource.Rate;
                    cost += resourceCost;
                    totalResourceCost += resourceCost;
                    task.EffortHours += (decimal)effortDays * (decimal)project.HoursPerDay;
                    totalEffort += (decimal)effortDays * (decimal)project.HoursPerDay;
                    resource.AssignedDays += effortDays;
                }
                else
                {
                    var materialCost = resource.Rate * (decimal)Math.Max(1, resource.MaxUnits);
                    cost += materialCost;
                    totalResourceCost += materialCost;
                }

                var shareCost = resource.Kind == ResourceKind.Work
                    ? (decimal)effortDays * (decimal)project.HoursPerDay * resource.Rate
                    : resource.Rate * (decimal)Math.Max(1, resource.MaxUnits);
                resource.Cost += shareCost;
                resource.SpentCost += shareCost * (decimal)(task.Progress / 100.0);
                if (task.Progress > 0 || task.Start.Date <= DateTime.Today)
                    resource.CommittedCost += shareCost;
                resource.AssignedTaskCount++;
            }

            task.Cost = cost;
            var weight = Math.Max(1, duration);
            progressWeight += weight;
            progressSum += task.Progress * weight;
            if (task.IsDone) done++;
            if (task.IsLate) late++;
        }

        // Summaries roll up their descendants.
        foreach (var summary in summaries.OrderByDescending(t => t.Level))
        {
            var descendants = new List<ProjectTask>();
            CollectLeaves(summary, descendants);
            if (descendants.Count > 0)
            {
                summary.Start = descendants.Min(t => t.Start);
                summary.Finish = descendants.Max(t => t.Finish);
                summary.DurationDays = Math.Max(1, WorkingDaysInclusive(summary.Start, summary.Finish));
                var weight = descendants.Sum(t => Math.Max(1, t.DurationDays));
                summary.Progress = weight > 0 ? descendants.Sum(t => t.Progress * Math.Max(1, t.DurationDays)) / weight : 0;
                summary.Cost = descendants.Sum(t => t.Cost) + summary.FixedCost;
                totalFixedCost += summary.FixedCost;
                summary.EffortHours = descendants.Sum(t => t.EffortHours);
                summary.IsCritical = descendants.Any(t => t.IsCritical);
            }
            else
            {
                summary.Start = start;
                summary.Finish = AddWorkingDays(start, Math.Max(1, summary.DurationDays) - 1);
                summary.Progress = Math.Clamp(summary.Progress, 0, 100);
                summary.Cost = summary.FixedCost;
                totalFixedCost += summary.FixedCost;
            }
        }

        var allFinish = project.Tasks.Count == 0
            ? start
            : project.Tasks.Max(t => t.Finish < start ? start : t.Finish);
        var allStart = project.Tasks.Count == 0
            ? start
            : project.Tasks.Where(t => t.Kind != TaskKind.Summary).Select(t => t.Start).DefaultIfEmpty(start).Min();

        var rootCost = roots.Sum(t => t.Cost) + summaries.Where(t => t.ParentId == 0 || !byId.ContainsKey(t.ParentId)).Sum(t => 0m);
        // Root summaries already include children; only count roots to avoid double counting.
        var totalCost = roots.Sum(t => t.Cost);
        if (roots.Count == 0) totalCost = leaves.Sum(t => t.Cost);

        var totalWorkingDays = Math.Max(1, WorkingDaysInclusive(allStart, allFinish));
        ComputeDailyLoads(project, leaves, allStart, allFinish);
        ComputeMaterialReadiness(project);

        project.Summary = new ScheduleSummary
        {
            Start = allStart,
            Finish = allFinish,
            Progress = progressWeight > 0 ? progressSum / progressWeight : 0,
            TotalCost = totalCost,
            ResourceCost = totalResourceCost,
            FixedCost = totalFixedCost,
            EffortHours = totalEffort,
            TaskCount = leaves.Count,
            DoneCount = done,
            LateCount = late,
            CriticalCount = critical,
            WorkingDays = totalWorkingDays,
            ResourceCount = project.Resources.Count(r => r.Kind == ResourceKind.Work)
        };
    }

    private static void ComputeMaterialReadiness(Project project)
    {
        foreach (var order in project.Orders)
            order.ExpectedDate = AddWorkingDays(order.OrderDate, Math.Max(0, order.LeadTimeDays));

        foreach (var task in project.Tasks)
        {
            var orders = project.Orders.Where(o => o.TaskIds.Contains(task.Id)).ToList();
            if (orders.Count == 0) continue;
            var ready = orders.Max(o => o.ReadyDate);
            task.MaterialReadyDate = ready;
            if (ready.Date > task.Start.Date)
            {
                var names = orders.Where(o => o.ReadyDate.Date > task.Start.Date)
                    .Select(o => $"{o.Name} ({o.ReadyDate:dd/MM})");
                task.MaterialRiskInfo = "Materiale non pronto: " + string.Join(", ", names);
            }
        }
    }

    private static void ComputeDailyLoads(Project project, List<ProjectTask> leaves, DateTime start, DateTime finish)
    {
        var days = new List<DateTime>();
        for (var d = start.Date; d <= finish.Date && days.Count < 400; d = d.AddDays(1))
            if (IsWorkingDay(d)) days.Add(d);

        var notes = new Dictionary<int, List<string>>();
        foreach (var resource in project.Resources.Where(r => r.Kind == ResourceKind.Work))
        {
            var assigned = leaves.Where(t => t.ResourceIds.Contains(resource.Id)).ToList();
            var series = new List<ResourceLoadDay>(days.Count);
            foreach (var day in days)
            {
                var overlaps = resource.Unavailability
                    .Where(u => u.StartDate.Date <= day && day <= u.EndDate.Date)
                    .Select(u => Math.Max(0, u.Units))
                    .ToList();
                var units = overlaps.Count == 0 ? resource.MaxUnits : overlaps.Min();
                var capacity = project.HoursPerDay * CapacityFactor * Math.Max(0, units);
                var active = assigned.Where(t => t.Start.Date <= day && t.Finish.Date >= day).ToList();
                var hours = new double[HourSlots.Length];
                foreach (var task in active)
                {
                    var effort = task.PlannedEffortDays > 0 ? task.PlannedEffortDays : task.DurationDays;
                    var daily = project.HoursPerDay * effort / Math.Max(1, task.DurationDays);
                    var perSlot = daily / HourSlots.Length;
                    for (var s = 0; s < hours.Length; s++) hours[s] += perSlot;
                }
                var point = new ResourceLoadDay
                {
                    Date = day,
                    Load = hours.Sum(),
                    Capacity = capacity,
                    Hours = hours,
                    CausedBy = string.Join(", ", active.Select(t => t.Name))
                };
                foreach (var task in active)
                {
                    task.OverloadRatio = Math.Max(task.OverloadRatio, point.Ratio);
                    if (!point.IsOverload) continue;
                    var note = $"{resource.Initials} {day:dd/MM}";
                    if (!notes.TryGetValue(task.Id, out var list))
                        notes[task.Id] = list = new List<string>();
                    if (!list.Contains(note)) list.Add(note);
                }
                series.Add(point);
            }

            resource.LoadSeries = series;
            resource.TotalCapacityHours = series.Sum(s => s.Capacity);
            resource.TotalLoadHours = series.Sum(s => s.Load);
            resource.UtilizationPercent = resource.TotalCapacityHours > 0
                ? Math.Min(500, resource.TotalLoadHours / resource.TotalCapacityHours * 100)
                : 0;
            resource.LoadPercent = resource.UtilizationPercent;
            resource.OverloadDays = series.Count(s => s.IsOverload);
            resource.PeakLoad = series.Count == 0 ? 0 : series.Max(s => s.Ratio);
        }

        foreach (var (taskId, list) in notes)
        {
            var task = project.FindTask(taskId);
            if (task == null) continue;
            task.HasResourceOverload = true;
            task.OverloadInfo = string.Join(" · ", list);
        }
    }

    private static void AssignWbs(ProjectTask task, string wbs, int level, HashSet<int> seen)
    {
        if (!seen.Add(task.Id)) return;
        task.Wbs = wbs;
        task.Level = level;
        for (var i = 0; i < task.Children.Count; i++)
        {
            AssignWbs(task.Children[i], wbs + "." + (i + 1).ToString(CultureInfo.InvariantCulture), level + 1, seen);
        }
    }

    private static void CollectLeaves(ProjectTask task, List<ProjectTask> result)
    {
        if (task.Children.Count == 0)
        {
            if (task.Kind != TaskKind.Summary) result.Add(task);
            return;
        }
        foreach (var child in task.Children) CollectLeaves(child, result);
    }
}
