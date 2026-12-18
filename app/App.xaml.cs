using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AuroraPlan.Models;
using AuroraPlan.Services;
using AuroraPlan.ViewModels;

namespace AuroraPlan;

public partial class App : Application
{
    public static bool IsScreenshotMode { get; private set; }
    public static string? ScreenshotPath { get; private set; }
    public static string? OpenProjectPath { get; private set; }

    public static string? StartupPage { get; private set; }

    public App()
    {
        var culture = CultureInfo.GetCultureInfo("it-IT");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("it-IT")));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.ApplySaved();
        DispatcherUnhandledException += OnUnhandled;

        for (var i = 0; i < e.Args.Length; i++)
        {
            if (string.Equals(e.Args[i], "--screenshot", StringComparison.OrdinalIgnoreCase) && i + 1 < e.Args.Length)
            {
                IsScreenshotMode = true;
                var path = e.Args[i + 1];
                ScreenshotPath = Path.GetFullPath(path);
            }
            else if (string.Equals(e.Args[i], "--page", StringComparison.OrdinalIgnoreCase) && i + 1 < e.Args.Length)
            {
                StartupPage = e.Args[i + 1].Trim().ToLowerInvariant();
            }
            else if (string.Equals(e.Args[i], "--open", StringComparison.OrdinalIgnoreCase) && i + 1 < e.Args.Length)
            {
                OpenProjectPath = Path.GetFullPath(e.Args[i + 1]);
            }
            else if (string.Equals(e.Args[i], "--inspect", StringComparison.OrdinalIgnoreCase) && i + 1 < e.Args.Length)
            {
                InspectImage(Path.GetFullPath(e.Args[i + 1]));
                Shutdown();
                return;
            }
            else if (string.Equals(e.Args[i], "--selftest", StringComparison.OrdinalIgnoreCase) && i + 1 < e.Args.Length)
            {
                RunSelfTest(Path.GetFullPath(e.Args[i + 1]));
                Shutdown();
                return;
            }
        }

        var window = new MainWindow(ScreenshotPath);
        MainWindow = window;
        if (OpenProjectPath != null) window.OpenProjectForTest(OpenProjectPath);
        window.ApplyThemeVisuals();
        window.Show();
    }

    private static void RunSelfTest(string reportPath)
    {
        var lines = new List<string>();
        var failures = 0;

        void Check(bool ok, string name, string detail = "")
        {
            lines.Add((ok ? "PASS  " : "FAIL  ") + name + (detail.Length == 0 ? "" : "  [" + detail + "]"));
            if (!ok) failures++;
        }

        try
        {
            var demo = DemoProject.Create();
            Check(demo.Tasks.Count == 19, "demo: 19 attività", demo.Tasks.Count.ToString());
            Check(demo.Summary.TaskCount == 14, "demo: 14 attività foglia", demo.Summary.TaskCount.ToString());
            Check(demo.Summary.Finish > demo.Summary.Start, "demo: fine dopo inizio",
                demo.Summary.Start.ToString("yyyy-MM-dd") + ".." + demo.Summary.Finish.ToString("yyyy-MM-dd"));
            Check(demo.Summary.CriticalCount > 0, "demo: percorso critico", demo.Summary.CriticalCount.ToString());
            Check(demo.Summary.LateCount == 0, "demo: nessuna attività in ritardo", demo.Summary.LateCount.ToString());
            var pertLeaves = demo.Tasks.Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0).ToList();
            Check(pertLeaves.Count > 0 && pertLeaves.All(t => t.LateStart >= t.Start && t.LateFinish >= t.Finish),
                "PERT: tempi tardivi non anticipano i precoci",
                pertLeaves.Count == 0 ? "-" : $"{pertLeaves[0].Start:dd/MM}..{pertLeaves[0].LateStart:dd/MM}");
            Check(pertLeaves.Where(t => t.IsCritical).All(t => t.LateStart == t.Start && t.LateFinish == t.Finish),
                "PERT: attività critiche senza margine");
            Check(demo.Tasks.All(t => t.Kind != TaskKind.Milestone || t.DurationDays == 0), "demo: milestone senza durata");

            var vm = new MainViewModel();
            Check(vm.Project.Tasks.Count == 19, "vm: progetto demo caricato", vm.Project.Tasks.Count.ToString());
            Check(vm.Progress > 0 && vm.Progress < 100, "vm: avanzamento intermedio", vm.ProgressText);
            Check(vm.TaskRows.Count == vm.Project.Tasks.Count, "foglio: una riga per attività",
                vm.TaskRows.Count + "/" + vm.Project.Tasks.Count);
            Check(vm.TaskRows.Count > 0 && vm.TaskRows[0].Wbs == "1", "foglio: WBS di apertura",
                vm.TaskRows.Count > 0 ? vm.TaskRows[0].Wbs : "-");
            Check(vm.Project.BaselineSavedAt.HasValue && vm.Project.Tasks.All(t => t.HasBaseline),
                "baseline: demo con riferimento salvato");

            var demoStart = vm.Project.StartDate;
            vm.SaveBaseline();
            Check(vm.Project.Tasks.All(t => t.BaselineStart == t.Start && t.BaselineFinish == t.Finish),
                "baseline: date attuali registrate");
            vm.UpdateProjectSettings("Lancio Aurora esteso", "Piano aggiornato dal test", demoStart.AddDays(7), 6);
            Check(vm.Project.Name == "Lancio Aurora esteso" && Math.Abs(vm.Project.HoursPerDay - 6) < 0.01,
                "impostazioni: nome e ore giornaliere");
            Check(Math.Abs((vm.Project.StartDate - demoStart.AddDays(7)).TotalDays) < 0.5,
                "impostazioni: nuova data di avvio", vm.Project.StartDate.ToString("yyyy-MM-dd"));
            Check(vm.BaselineDeltaText.Contains("dopo") || vm.BaselineDeltaText.Contains("prima") ||
                  vm.BaselineDeltaText.Contains("linea"), "baseline: confronto date", vm.BaselineDeltaText);

            var first = vm.Project.Tasks.First(t => t.Kind == TaskKind.Task);
            var beforeCount = vm.Project.Tasks.Count;
            var created = vm.AddTask(new ProjectTask { Name = "Attività test", DurationDays = 2 }, first);
            Check(vm.Project.Tasks.Count == beforeCount + 1, "crud: aggiunta attività",
                vm.Project.Tasks.Count.ToString());
            Check(created.Wbs.Length > 0, "crud: WBS calcolata", created.Wbs);
            Check(created.ParentId == first.ParentId, "crud: stessa fase dell'attività selezionata",
                created.ParentId.ToString());

            vm.UpdateTask(created, new ProjectTask
            {
                Name = "Milestone test",
                Kind = TaskKind.Milestone,
                Progress = 50,
                PredecessorIds = new List<int> { first.Id }
            });
            Check(created.Kind == TaskKind.Milestone && created.DurationDays == 0, "crud: modifica in milestone");
            Check(created.PredecessorIds.Contains(first.Id), "crud: predecessore salvato");
            Check(created.IsCritical || created.SlackDays >= 0, "crud: pianificazione milestone");

            var rootA = vm.AddTask(new ProjectTask { Name = "Test A", DurationDays = 1 }, null);
            var rootB = vm.AddTask(new ProjectTask { Name = "Test B", DurationDays = 1 }, rootA);
            Check(vm.IndentTask(rootB), "gerarchia: rientro");
            Check(rootB.ParentId == rootA.Id && rootA.Kind == TaskKind.Summary, "gerarchia: figlio e fase");
            Check(vm.OutdentTask(rootB), "gerarchia: uscita");
            Check(rootB.ParentId == 0, "gerarchia: di nuovo al primo livello");

            var resource = vm.AddResource(new ProjectResource
            {
                Name = "Tester Automatico",
                Role = "QA",
                Kind = ResourceKind.Work,
                Rate = 20,
                MaxUnits = 1
            });
            Check(vm.Project.Resources.Any(r => r.Id == resource.Id), "risorse: aggiunta");
            vm.UpdateResource(resource, new ProjectResource
            {
                Name = "Tester Automatico",
                Role = "QA Senior",
                Kind = ResourceKind.Work,
                Rate = 30,
                MaxUnits = 1
            });
            Check(resource.Role == "QA Senior" && resource.Rate == 30, "risorse: modifica");

            var directory = Path.GetDirectoryName(reportPath);
            if (string.IsNullOrEmpty(directory)) directory = ".";
            var runDirectory = Path.Combine(directory, "selftest-" + DateTime.Now.ToString("HHmmssfff"));
            Directory.CreateDirectory(runDirectory);

            var projectPath = Path.Combine(runDirectory, "selftest.aplan");
            var csvPath = Path.Combine(runDirectory, "selftest.csv");
            vm.SaveProject(projectPath);
            Check(File.Exists(projectPath) && new FileInfo(projectPath).Length > 200, "file: salvataggio progetto");

            var reopened = new MainViewModel();
            reopened.OpenProject(projectPath);
            Check(reopened.Project.Tasks.Count == vm.Project.Tasks.Count, "file: riapertura attività",
                reopened.Project.Tasks.Count + "/" + vm.Project.Tasks.Count);
            Check(reopened.Project.Resources.Count == vm.Project.Resources.Count, "file: riapertura risorse",
                reopened.Project.Resources.Count + "/" + vm.Project.Resources.Count);
            Check(Math.Abs((reopened.Project.Summary.Finish - vm.Project.Summary.Finish).TotalDays) < 0.5,
                "file: stessa data di fine", reopened.Project.Summary.Finish.ToString("yyyy-MM-dd"));
            Check(reopened.Project.Tasks.Any(t => t.HasBaseline) && reopened.Project.BaselineSavedAt.HasValue,
                "file: baseline riaperta");
            Check(Math.Abs(reopened.Project.HoursPerDay - 6) < 0.01, "file: ore giornaliere riaperte",
                reopened.Project.HoursPerDay.ToString("0.#"));

            reopened.ExportCsv(csvPath);
            var csv = File.ReadAllText(csvPath);
            Check(csv.Contains("WBS;Attività"), "file: intestazione CSV");
            Check(csv.Contains("Milestone test"), "file: contenuto CSV");

            var resourceCount = reopened.Project.Resources.Count;
            var reopenedResource = reopened.Project.Resources.Last();
            reopened.DeleteResource(reopenedResource);
            Check(reopened.Project.Resources.Count == resourceCount - 1, "risorse: eliminazione");

            var taskCount = reopened.Project.Tasks.Count;
            var lastRoot = reopened.Project.Tasks.Last(t => t.ParentId == 0);
            var removed = reopened.DeleteTask(lastRoot);
            Check(reopened.Project.Tasks.Count < taskCount && removed >= 1, "crud: eliminazione attività");

            reopened.NewProject("Progetto vuoto test", DateTime.Today);
            Check(reopened.Project.Name == "Progetto vuoto test" && reopened.Project.Tasks.Count == 0,
                "progetto: nuovo piano vuoto");
            Check(reopened.Project.Summary.TaskCount == 0, "progetto: riepilogo vuoto coerente");
        }
        catch (Exception ex)
        {
            failures++;
            lines.Add("FAIL  eccezione: " + ex);
        }

        lines.Add(failures == 0 ? "RISULTATO: tutti i controlli superati" : "RISULTATO: " + failures + " controlli falliti");
        WriteTextRobust(reportPath, string.Join(Environment.NewLine, lines));
    }

    private static void InspectImage(string path)
    {
        var report = path + ".txt";
        try
        {
            using var stream = File.OpenRead(path);
            var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[0];
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            var stride = converted.PixelWidth * 4;
            var pixels = new byte[stride * converted.PixelHeight];
            converted.CopyPixels(pixels, stride, 0);

            var colors = new HashSet<int>();
            long luma = 0;
            var samples = 0;
            long accent = 0;
            long violet = 0;
            long bright = 0;
            long peach = 0;
            var cellLuma = new long[12];
            var cellAccent = new long[12];
            var cellSamples = new long[12];
            for (var y = 0; y < converted.PixelHeight; y += 7)
            {
                for (var x = 0; x < converted.PixelWidth; x += 7)
                {
                    var offset = y * stride + x * 4;
                    var b = pixels[offset];
                    var g = pixels[offset + 1];
                    var r = pixels[offset + 2];
                    colors.Add((r << 16) | (g << 8) | b);
                    var l = (r * 299 + g * 587 + b * 114) / 1000;
                    luma += l;
                    samples++;
                    if (l > 160) bright++;
                    var isAccent = b > 130 && b > r + 45 && g > r + 25;
                    if (isAccent) accent++;
                    if (r > 95 && b > 140 && r > g + 25) violet++;
                    if (r > 150 && g > 100 && b < g - 20) peach++;
                    var cell = (y * 4 / converted.PixelHeight) * 3 + (x * 3 / converted.PixelWidth);
                    cellLuma[cell] += l;
                    cellSamples[cell]++;
                    if (isAccent) cellAccent[cell]++;
                }
            }

            var grid = new System.Text.StringBuilder();
            for (var row = 0; row < 4; row++)
            {
                for (var col = 0; col < 3; col++)
                {
                    var cell = row * 3 + col;
                    if (col > 0) grid.Append("  ");
                    grid.Append($"L{(cellSamples[cell] == 0 ? 0 : cellLuma[cell] / cellSamples[cell])}");
                    grid.Append($" a{(cellSamples[cell] == 0 ? 0 : cellAccent[cell] * 100 / cellSamples[cell])}%");
                }
                grid.Append('\n');
            }

            WriteTextRobust(report,
                $"width={converted.PixelWidth}\nheight={converted.PixelHeight}\n" +
                $"sampledColors={colors.Count}\naverageLuma={(samples == 0 ? 0 : luma / samples)}\n" +
                $"brightShare={(samples == 0 ? 0 : bright * 1000 / samples) / 10.0}%\n" +
                $"accentShare={(samples == 0 ? 0 : accent * 1000 / samples) / 10.0}%\n" +
                $"violetShare={(samples == 0 ? 0 : violet * 1000 / samples) / 10.0}%\n" +
                $"warmShare={(samples == 0 ? 0 : peach * 1000 / samples) / 10.0}%\n" +
                "grid:\n" + grid +
                $"bytes={new FileInfo(path).Length}\n");
        }
        catch (Exception ex)
        {
            WriteTextRobust(report, "error: " + ex.Message);
        }
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            var log = Path.Combine(Path.GetTempPath(), "aurora-plan-error.log");
            File.AppendAllText(log, DateTime.Now.ToString("s") + "  " + e.Exception + Environment.NewLine + Environment.NewLine);
        }
        catch
        {
            // ignored
        }

        if (IsScreenshotMode)
        {
            e.Handled = true;
            Shutdown(1);
            return;
        }

        MessageBox.Show("Si è verificato un problema imprevisto.\n\n" + e.Exception.Message,
            "Aurora Plan", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void WriteTextRobust(string path, string contents)
    {
        try
        {
            if (File.Exists(path))
            {
                try
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                }
                catch
                {
                    // ignored
                }
            }
            File.WriteAllText(path, contents);
            return;
        }
        catch (IOException)
        {
            // locked, use an alternate file
        }
        catch (UnauthorizedAccessException)
        {
            // same
        }

        var directory = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(directory)) directory = ".";
        var alternate = Path.Combine(directory,
            Path.GetFileNameWithoutExtension(path) + "-" + DateTime.Now.ToString("HHmmssfff") + Path.GetExtension(path));
        File.WriteAllText(alternate, contents);
    }
}
