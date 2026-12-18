using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using AuroraPlan.Models;
using AuroraPlan.Dialogs;
using AuroraPlan.ViewModels;
using AuroraPlan.Services;
using AuroraPlan.Views;
using Microsoft.Win32;

namespace AuroraPlan;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly Dictionary<string, UserControl> _pages = new();
    private readonly string? _screenshotPath;
    private DispatcherTimer? _toastTimer;
    private DispatcherTimer? _shotTimer;
    private DispatcherTimer? _clockTimer;
    private int _renderedFrames;
    private DateTime _shotStarted;
    private bool _capturing;
    private bool _forceClose;
    private string _currentTag = "";

    public MainWindow(string? screenshotPath = null)
    {
        InitializeComponent();
        _screenshotPath = screenshotPath;
        _vm = new MainViewModel();
        DataContext = _vm;

        ApplyShellTheme();
        ThemeManager.ThemeChanged += () => Dispatcher.Invoke(ApplyShellTheme);
        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => KestrelClock.Text = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Start();

        _pages["dashboard"] = new DashboardView();
        _pages["tasks"] = new TaskSheetView();
        _pages["pbs"] = new PbsView();
        _pages["cbs"] = new CbsView();
        _pages["gantt"] = new GanttPage();
        _pages["network"] = new NetworkView();
        _pages["resources"] = new ResourcesView();
        _pages["load"] = new ResourceLoadView();
        _pages["kanban"] = new ResourceKanbanView();
        _pages["suppliers"] = new SuppliersView();
        _pages["orders"] = new OrdersView();
        _pages["calendar"] = new CalendarPage();
        _pages["report"] = new ReportView();
        _pages["charter"] = new CharterView();

        foreach (var page in _pages.Values.Distinct())
        {
            page.DataContext = _vm;
            if (page is IProjectPage projectPage)
                projectPage.AttachProject(_vm.Project);
        }

        _vm.ProjectReplaced += () =>
        {
            foreach (var page in _pages.Values.Distinct())
            {
                if (page is IProjectPage projectPage)
                    projectPage.AttachProject(_vm.Project);
            }
            Title = "Aurora Plan — " + _vm.Project.Name;
        };

        _vm.PropertyChanged += (_, e) =>
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(MainViewModel.ProjectName))
                Title = "Aurora Plan — " + _vm.Project.Name;
        };

        PreviewKeyDown += Window_PreviewKeyDown;
        StateChanged += (_, _) => UpdateMaximize();
        Loaded += OnLoaded;

        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero) HwndSource.FromHwnd(handle)?.AddHook(WndProc);
        };

        if (_screenshotPath != null)
        {
            ShowActivated = false;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            var work = SystemParameters.WorkArea;
            Width = Math.Min(1500, Math.Max(1100, work.Width - 32));
            Height = Math.Min(940, Math.Max(720, work.Height - 32));
            Left = work.Left + (work.Width - Width) / 2;
            Top = work.Top + (work.Height - Height) / 2;
            SourceInitialized += OnScreenshotSourceInitialized;
        }

        var startTag = App.StartupPage ?? "gantt";
        var startRadio = startTag switch
        {
            "dashboard" => NavDashboard,
            "tasks" => NavTasks,
            "pbs" => NavPbs,
            "cbs" => NavCbs,
            "network" => NavNetwork,
            "resources" => NavResources,
            "load" => NavLoad,
            "kanban" => NavKanban,
            "suppliers" => NavSuppliers,
            "orders" => NavOrders,
            "calendar" => NavCalendar,
            "report" => NavReport,
            "charter" => NavCharter,
            _ => NavGantt
        };
        startRadio.IsChecked = true;
        UpdateMaximize();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_screenshotPath == null) return;
        _shotStarted = DateTime.Now;
        CompositionTarget.Rendering += OnScreenshotFrame;
        _shotTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _shotTimer.Tick += (_, _) =>
        {
            if (!_capturing && DateTime.Now - _shotStarted > TimeSpan.FromSeconds(6))
                CaptureScreenshot();
        };
        _shotTimer.Start();
    }

    private void OnScreenshotFrame(object? sender, EventArgs e)
    {
        if (_capturing) return;
        _renderedFrames++;
        if (_renderedFrames >= 120)
            CaptureScreenshot();
    }

    private void CaptureScreenshot()
    {
        if (_capturing || _screenshotPath == null) return;
        _capturing = true;
        CompositionTarget.Rendering -= OnScreenshotFrame;
        _shotTimer?.Stop();

        Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                UpdateLayout();
                RootBorder.UpdateLayout();
                var dpi = VisualTreeHelper.GetDpi(RootBorder);
                var width = Math.Max(1, (int)Math.Ceiling(RootBorder.ActualWidth * dpi.DpiScaleX));
                var height = Math.Max(1, (int)Math.Ceiling(RootBorder.ActualHeight * dpi.DpiScaleY));
                var bitmap = new RenderTargetBitmap(width, height, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
                bitmap.Render(RootBorder);

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                var directory = Path.GetDirectoryName(_screenshotPath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                WriteScreenshot(encoder, _screenshotPath);
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(Path.Combine(Path.GetTempPath(), "aurora-plan-error.log"),
                        DateTime.Now.ToString("s") + " screenshot: " + ex + Environment.NewLine);
                }
                catch
                {
                    // ignored
                }
            }
            finally
            {
                Application.Current.Shutdown();
            }
        }), DispatcherPriority.ContextIdle);
    }

    private static void WriteScreenshot(PngBitmapEncoder encoder, string path)
    {
        for (var attempt = 0; attempt < 12; attempt++)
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

                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
                    encoder.Save(stream);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A reader or the virus scanner may hold the file for a moment; retry the same path.
                if (attempt == 11) break;
                Thread.Sleep(200);
            }
        }

        var directory = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(directory)) directory = ".";
        var alternate = Path.Combine(directory,
            Path.GetFileNameWithoutExtension(path) + "-" + DateTime.Now.ToString("HHmmss") + ".png");
        using var fallback = new FileStream(alternate, FileMode.Create, FileAccess.Write, FileShare.Read);
        encoder.Save(fallback);
    }

    private void OnScreenshotSourceInitialized(object? sender, EventArgs e)
    {
        if (_screenshotPath == null) return;
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        const uint swpNoSize = 0x0001;
        const uint swpNoMove = 0x0002;
        const uint swpNoActivate = 0x0010;
        SetWindowPos(handle, new IntPtr(1), 0, 0, 0, 0, swpNoSize | swpNoMove | swpNoActivate);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointApi
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectApi
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public RectApi Monitor;
        public RectApi Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public PointApi Reserved;
        public PointApi MaxSize;
        public PointApi MaxPosition;
        public PointApi MinTrackSize;
        public PointApi MaxTrackSize;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0024 && lParam != IntPtr.Zero) // WM_GETMINMAXINFO
        {
            var monitor = MonitorFromWindow(hwnd, 2); // MONITOR_DEFAULTTONEAREST
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            var mi = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref mi))
            {
                // su monitor multipli Windows somma l'origine del monitor a ptMaxPosition
                info.MaxPosition = new PointApi { X = 0, Y = 0 };
                info.MaxSize = new PointApi
                {
                    X = mi.Work.Right - mi.Work.Left,
                    Y = mi.Work.Bottom - mi.Work.Top
                };
                Marshal.StructureToPtr(info, lParam, false);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    private void UpdateMaximize()
    {
        var maximized = WindowState == WindowState.Maximized;
        try
        {
            MaximizeIcon.Data = Geometry.Parse(maximized
                ? "M6,8 H18 V18 H6 Z M9,8 V6 H18 V15 H16"
                : "M5,5 H19 V19 H5 Z");
            var chrome = WindowChrome.GetWindowChrome(this);
            if (chrome != null)
                chrome.ResizeBorderThickness = maximized ? new Thickness(0) : new Thickness(7);
            RootBorder.Margin = new Thickness(0);
        }
        catch
        {
            // ignored
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<Button>((DependencyObject)e.OriginalSource) != null) return;
        if (FindAncestor<TextBox>((DependencyObject)e.OriginalSource) != null) return;
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }
        try
        {
            DragMove();
        }
        catch
        {
            // ignored
        }
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match) return match;
            current = current is Visual or Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current) ?? (current as FrameworkContentElement)?.Parent;
        }
        return null;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (ContentHost == null) return;
        if (sender is not RadioButton { Tag: string tag }) return;
        Navigate(tag);
    }

    private void Navigate(string tag)
    {
        if (!_pages.TryGetValue(tag, out var page)) return;
        _currentTag = tag;
        ContentHost.Content = page;
    }

    public void NavigateTo(string tag)
    {
        var radio = tag switch
        {
            "dashboard" => NavDashboard,
            "tasks" => NavTasks,
            "pbs" => NavPbs,
            "cbs" => NavCbs,
            "gantt" => NavGantt,
            "network" => NavNetwork,
            "resources" => NavResources,
            "load" => NavLoad,
            "kanban" => NavKanban,
            "suppliers" => NavSuppliers,
            "orders" => NavOrders,
            "calendar" => NavCalendar,
            "report" => NavReport,
            "charter" => NavCharter,
            _ => null
        };

        if (radio != null)
        {
            if (radio.IsChecked == true) Navigate(tag);
            else radio.IsChecked = true;
            return;
        }

        Navigate(tag);
    }

    public void OpenTaskInGantt(ProjectTask task)
    {
        NavGantt.IsChecked = true;
        if (_pages["gantt"] is GanttPage page)
            page.SelectTask(task);
    }

    private void ProjectSettings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ProjectSettingsDialog(_vm.Project) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        _vm.UpdateProjectSettings(dialog.ProjectName, dialog.Description, dialog.StartDate, dialog.HoursPerDay);
        ShowToast("Impostazioni del progetto aggiornate");
    }

    public void OpenProjectForTest(string path) => _vm.OpenProject(path);
    private void NewProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new NewProjectDialog(_vm.Project.Name) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _vm.NewProject(dialog.ProjectName, dialog.StartDate);
            _forceClose = false;
            ShowToast("Nuovo progetto creato");
        }
    }

    private void OpenProject_Click(object sender, RoutedEventArgs e) => OpenProjectInteractive();

    public void OpenProjectInteractive()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Apri progetto",
            Filter = "Progetti Aurora (*.aplan;*.json)|*.aplan;*.json|Tutti i file (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _vm.OpenProject(dialog.FileName);
            _forceClose = false;
            ShowToast("Progetto aperto");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Impossibile aprire il progetto.\n\n" + ex.Message, "Aurora Plan",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveProject_Click(object sender, RoutedEventArgs e) => SaveProjectInteractive();

    public bool SaveProjectInteractive()
    {
        var path = _vm.FilePath;
        if (path == null)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Salva progetto",
                Filter = "Progetto Aurora (*.aplan)|*.aplan|JSON (*.json)|*.json",
                DefaultExt = ".aplan",
                AddExtension = true,
                FileName = SanitizeFileName(_vm.Project.Name) + ".aplan"
            };
            if (dialog.ShowDialog(this) != true) return false;
            path = dialog.FileName;
        }

        try
        {
            _vm.SaveProject(path);
            ShowToast("Progetto salvato");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Impossibile salvare il progetto.\n\n" + ex.Message, "Aurora Plan",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    public void ExportCsvInteractive()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Esporta report CSV",
            Filter = "CSV (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = SanitizeFileName(_vm.Project.Name) + ".csv"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _vm.ExportCsv(dialog.FileName);
            ShowToast("Report esportato in CSV");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Impossibile esportare il report.\n\n" + ex.Message, "Aurora Plan",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public void ShowToast(string message)
    {
        ToastText.Text = message;
        Toast.Visibility = Visibility.Visible;
        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.6) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer?.Stop();
            Toast.Visibility = Visibility.Collapsed;
        };
        _toastTimer.Start();
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '-');
        return string.IsNullOrWhiteSpace(name) ? "progetto" : name.Trim();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var task = _vm.SearchTask(SearchBox.Text);
        if (task == null)
        {
            ShowToast("Nessuna attività trovata");
            return;
        }

        NavGantt.IsChecked = true;
        if (_pages["gantt"] is GanttPage page)
        {
            page.SelectTask(task);
        }
        Keyboard.ClearFocus();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.S)
            {
                SaveProjectInteractive();
                e.Handled = true;
            }
            else if (e.Key == Key.O)
            {
                OpenProjectInteractive();
                e.Handled = true;
            }
            else if (e.Key == Key.N)
            {
                NewProject_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.OemComma)
            {
                ProjectSettings_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.F4)
        {
            Close();
            e.Handled = true;
        }
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        var name = ThemeManager.CycleNext();
        if (name.Contains("Kestrel", StringComparison.OrdinalIgnoreCase)) NavigateTo("dashboard");
        ShowToast("Tema grafico: " + name);
    }

    /// <summary>
    /// Il tema non aggiunge pagine: cambia la configurazione dell'intera finestra
    /// (larghezza e raggruppamenti della sidebar, etichette, orologio nella barra).
    /// </summary>
    private void ApplyShellTheme()
    {
        if (SidebarColumn == null || WorkspaceLabel == null) return;
        var kestrel = ThemeManager.Name.Contains("Kestrel", StringComparison.OrdinalIgnoreCase);
        SidebarColumn.Width = new GridLength(kestrel ? 250 : 228);
        WorkspaceLabel.Text = kestrel ? "MONITOR" : "SPAZIO DI LAVORO";
        ProjectActiveLabel.Text = kestrel ? "PROJECT STATUS" : "PROGETTO ATTIVO";
        GroupAnalisi.Visibility = kestrel ? Visibility.Visible : Visibility.Collapsed;
        GroupAccount.Visibility = kestrel ? Visibility.Visible : Visibility.Collapsed;
        KestrelClock.Visibility = kestrel ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        UpdateMaximize();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_screenshotPath != null)
        {
            base.OnClosing(e);
            return;
        }

        if (_vm.IsDirty && !_forceClose)
        {
            var answer = MessageBox.Show(this,
                "Il progetto contiene modifiche non salvate.\nVuoi salvare prima di uscire?",
                "Aurora Plan", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Cancel || (answer == MessageBoxResult.Yes && !SaveProjectInteractive()))
            {
                e.Cancel = true;
                return;
            }
        }

        base.OnClosing(e);
    }
}
