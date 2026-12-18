using System.Windows;
using System.Windows.Media;

namespace AuroraPlan.Services;

/// <summary>Recupera i brush dinamici generati per i temi.</summary>
public static class ThemeColors
{
    public static Brush Brush(string key)
        => Application.Current?.Resources[key] as Brush ?? Brushes.Transparent;
}
