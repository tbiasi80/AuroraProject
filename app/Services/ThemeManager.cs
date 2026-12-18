using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace AuroraPlan.Services;

/// <summary>
/// Carica i temi da file XAML esterni nella cartella Themes/, accanto all'eseguibile.
/// Ogni file è un ResourceDictionary con brush e gradienti: modificarlo cambia
/// l'interfaccia senza ricompilare, come un foglio CSS.
/// </summary>
public static class ThemeManager
{
    private sealed record ThemeFile(string Name, ResourceDictionary Resources);

    private static readonly List<ThemeFile> Themes = new();
    public static int Current { get; private set; }
    public static string Name => Themes.Count == 0 ? "Predefinito" : Themes[Math.Clamp(Current, 0, Themes.Count - 1)].Name;

    public static event Action? ThemeChanged;

    private static string ThemesPath => Path.Combine(AppContext.BaseDirectory, "Themes");
    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AuroraPlan", "theme.txt");

    static ThemeManager()
    {
        try
        {
            var dir = ThemesPath;
            if (Directory.Exists(dir))
            {
                foreach (var file in Directory.GetFiles(dir, "*.xaml").OrderBy(f => f))
                {
                    using var stream = File.OpenRead(file);
                    if (XamlReader.Load(stream) is ResourceDictionary dict)
                        Themes.Add(new ThemeFile(Path.GetFileNameWithoutExtension(file), dict));
                }
            }
        }
        catch
        {
            Themes.Clear();
        }

        if (Themes.Count == 0 && Application.Current != null)
        {
            var fallback = new ResourceDictionary();
            foreach (var key in Application.Current.Resources.Keys.OfType<string>()
                         .Where(k => k.Length == 7 && k[0] == 'C'))
                fallback[key] = Application.Current.Resources[key];
            Themes.Add(new ThemeFile("Predefinito", fallback));
        }
    }

    public static void ApplySaved()
    {
        var saved = "";
        try
        {
            if (File.Exists(SettingsPath)) saved = File.ReadAllText(SettingsPath).Trim();
        }
        catch { /* ignored */ }

        var index = 0;
        if (int.TryParse(saved, out var numeric)) index = Math.Clamp(numeric, 0, Math.Max(0, Themes.Count - 1));
        else
        {
            var found = Themes.FindIndex(t => string.Equals(t.Name, saved, StringComparison.OrdinalIgnoreCase));
            if (found >= 0) index = found;
        }
        Apply(index);
    }

    public static string CycleNext()
    {
        Apply((Current + 1) % Math.Max(1, Themes.Count));
        return Name;
    }

    public static void Apply(int index)
    {
        if (Themes.Count == 0) return;
        Current = Math.Clamp(index, 0, Themes.Count - 1);
        var theme = Themes[Current];
        foreach (var key in theme.Resources.Keys.OfType<string>())
            Application.Current.Resources[key] = theme.Resources[key];

        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, Name);
        }
        catch { /* ignored */ }
        ThemeChanged?.Invoke();
    }
}
