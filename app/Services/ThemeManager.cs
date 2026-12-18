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
    public static readonly string[] Names = { "Aurora", "Ocean", "Steel", "Sky" };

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
        new("#94A3B8", "#64748B", "#CBD5E1", "#475569",
            "#080B10", "#0E141C", "#141C26", "#0B1017", "#263241",
            "#E8EEF5", "#B8C5D2", "#94A3B8",
            new[] { "#94A3B8", "#7DD3FC", "#CBD5E1" },
            new[] { "#CBD5E1", "#94A3B8" },
            new[] { "#141C26", "#0B1017" },
            new[] { "#182231", "#0E1620", "#141E2B" }),
        new("#0EA5E9", "#0369A1", "#7DD3FC", "#38BDF8",
            "#050B12", "#081725", "#0B2033", "#07121D", "#15354B",
            "#E4F4FF", "#B8DDF2", "#8CB6CE",
            new[] { "#38BDF8", "#0EA5E9", "#7DD3FC" },
            new[] { "#7DD3FC", "#38BDF8" },
            new[] { "#0B2033", "#07121D" },
            new[] { "#0B2238", "#071525", "#0A1C30" })
    };

    public static int Current { get; private set; }
    public static string Name => Names[Math.Clamp(Current, 0, Names.Length - 1)];

    public static event Action? ThemeChanged;

    private static readonly Dictionary<string, Color> OriginalColors = new();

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
        TransformColors(Current);
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, Current.ToString());
        }
        catch { /* ignored */ }
        ThemeChanged?.Invoke();
    }

    private static void TransformColors(int index)
    {
        if (Application.Current == null) return;
        var tint = index switch
        {
            1 => (Color?)ColorOf("#38BDF8"),
            2 => ColorOf("#94A3B8"),
            3 => ColorOf("#0EA5E9"),
            _ => null
        };
        var strength = index switch { 1 => 0.18, 2 => 0.25, 3 => 0.20, _ => 0.0 };

        foreach (var key in Application.Current.Resources.Keys.OfType<string>()
                     .Where(k => k.Length == 7 && k[0] == 'C').ToList())
        {
            if (Application.Current.Resources[key] is not SolidColorBrush brush) continue;
            if (!OriginalColors.ContainsKey(key)) OriginalColors[key] = brush.Color;
            var original = OriginalColors[key];
            var color = original;
            if (tint.HasValue)
            {
                color = Color.FromArgb(original.A,
                    Blend(original.R, tint.Value.R, strength),
                    Blend(original.G, tint.Value.G, strength),
                    Blend(original.B, tint.Value.B, strength));
            }
            var target = brush.IsFrozen ? (SolidColorBrush)brush.Clone() : brush;
            target.Color = color;
            if (!ReferenceEquals(target, brush)) Application.Current.Resources[key] = target;
        }
    }

    private static byte Blend(byte a, byte b, double t)
        => (byte)Math.Clamp(Math.Round(a * (1 - t) + b * t), 0, 255);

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
