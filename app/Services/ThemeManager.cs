using System.IO;
using System.Windows;
using System.Windows.Media;

namespace AuroraPlan.Services;

/// <summary>
/// Quattro palette scure. Modifica i brush esistenti nelle risorse dell'app:
/// i riferimenti StaticResource puntano alla stessa istanza, quindi l'interfaccia
/// si aggiorna senza ricreare le viste.
/// </summary>
public static class ThemeManager
{
    public static readonly string[] Names = { "Aurora", "Ocean", "Emerald", "Sunset" };

    private sealed record Palette(
        string Accent, string AccentDeep, string Violet, string Selection,
        string App, string Panel, string PanelAlt, string Field, string Stroke,
        string Text, string Secondary, string Muted,
        string[] AccentGradient, string[] VioletGradient, string[] CardGradient, string[] HeroGradient);

    private static readonly Palette[] Palettes =
    {
        new("#22D3EE", "#0891B2", "#A78BFA", "#3B82F6",
            "#060A12", "#0B1422", "#0E1A2C", "#0A1320", "#1B2A42",
            "#EAF2FF", "#C2D5E8", "#A3B6CC",
            new[] { "#2DE2F2", "#38BDF8", "#818CF8" },
            new[] { "#A78BFA", "#7C6CF6" },
            new[] { "#0E1A2C", "#0A1220" },
            new[] { "#101F34", "#0B1524", "#101A30" }),
        new("#38BDF8", "#0284C7", "#60A5FA", "#2563EB",
            "#050A12", "#08121E", "#0B1828", "#07111D", "#14283E",
            "#E8F4FF", "#BED8EC", "#9BB4CC",
            new[] { "#38BDF8", "#0EA5E9", "#6366F1" },
            new[] { "#60A5FA", "#3B82F6" },
            new[] { "#0B1828", "#07111D" },
            new[] { "#0B1B2E", "#071321", "#0B1730" }),
        new("#34D399", "#059669", "#6EE7B7", "#10B981",
            "#050C0A", "#081A15", "#0B241D", "#071611", "#123D31",
            "#E6FFF5", "#BFE8D8", "#96C3B3",
            new[] { "#34D399", "#10B981", "#A7F3D0" },
            new[] { "#6EE7B7", "#34D399" },
            new[] { "#0B241D", "#071611" },
            new[] { "#0B2A21", "#071A14", "#0A221B" }),
        new("#FBBF24", "#D97706", "#F472B6", "#F59E0B",
            "#0C0908", "#18110D", "#21160F", "#130D0A", "#3A291D",
            "#FFF3E6", "#E6CCB8", "#BFA68F",
            new[] { "#FBBF24", "#F97316", "#F472B6" },
            new[] { "#F472B6", "#FB7185" },
            new[] { "#21160F", "#130D0A" },
            new[] { "#2A170F", "#1A0F0A", "#26140E" })
    };

    public static int Current { get; private set; }
    public static string Name => Names[Math.Clamp(Current, 0, Names.Length - 1)];

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AuroraPlan", "theme.txt");

    public static void ApplySaved()
    {
        var index = 0;
        try
        {
            if (File.Exists(SettingsPath) && int.TryParse(File.ReadAllText(SettingsPath).Trim(), out var saved))
                index = Math.Clamp(saved, 0, Names.Length - 1);
        }
        catch { /* ignored */ }
        Apply(index);
    }

    public static string CycleNext()
    {
        Apply((Current + 1) % Names.Length);
        return Name;
    }

    public static void Apply(int index)
    {
        Current = Math.Clamp(index, 0, Names.Length - 1);
        var p = Palettes[Current];
        Set("AccentBrush", p.Accent);
        Set("AccentDeepBrush", p.AccentDeep);
        Set("VioletBrush", p.Violet);
        Set("SelectionBrush", p.Selection);
        Set("AppBrush", p.App);
        Set("PanelBrush", p.Panel);
        Set("PanelAltBrush", p.PanelAlt);
        Set("FieldBrush", p.Field);
        Set("StrokeBrush", p.Stroke);
        Set("TextBrush", p.Text);
        Set("SecondaryBrush", p.Secondary);
        Set("MutedBrush", p.Muted);
        SetStops("AccentGradient", p.AccentGradient);
        SetStops("VioletGradient", p.VioletGradient);
        SetStops("CardGradient", p.CardGradient);
        SetStops("HeroGradient", p.HeroGradient);
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, Current.ToString());
        }
        catch { /* ignored */ }
    }

    private static Color ColorOf(string hex)
    {
        var value = hex.TrimStart('#');
        if (value.Length == 6) value = "FF" + value;
        return Color.FromArgb(
            Convert.ToByte(value.Substring(0, 2), 16),
            Convert.ToByte(value.Substring(2, 2), 16),
            Convert.ToByte(value.Substring(4, 2), 16),
            Convert.ToByte(value.Substring(6, 2), 16));
    }

    private static void Set(string key, string hex)
    {
        if (Application.Current?.Resources[key] is not SolidColorBrush brush) return;
        var target = brush.IsFrozen ? (SolidColorBrush)brush.Clone() : brush;
        target.Color = ColorOf(hex);
        if (!ReferenceEquals(target, brush)) Application.Current.Resources[key] = target;
    }

    private static void SetStops(string key, string[] colors)
    {
        if (Application.Current?.Resources[key] is not LinearGradientBrush gradient) return;
        var target = gradient.IsFrozen ? (LinearGradientBrush)gradient.Clone() : gradient;
        for (var i = 0; i < Math.Min(colors.Length, target.GradientStops.Count); i++)
            target.GradientStops[i].Color = ColorOf(colors[i]);
        if (!ReferenceEquals(target, gradient)) Application.Current.Resources[key] = target;
    }
}
