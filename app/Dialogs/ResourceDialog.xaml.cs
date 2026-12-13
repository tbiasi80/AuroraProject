using System.Globalization;
using System.Windows;
using System.Windows.Input;
using AuroraPlan.Models;

namespace AuroraPlan.Dialogs;

public partial class ResourceDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly ProjectResource? _resource;

    public ResourceDialog(Project project, ProjectResource? resource)
    {
        InitializeComponent();
        _resource = resource;

        if (resource == null)
        {
            TitleText.Text = "Nuova risorsa";
            SubtitleText.Text = "Persona o materiale del progetto";
            NameBox.Focus();
            return;
        }

        TitleText.Text = "Modifica risorsa";
        SubtitleText.Text = resource.Kind == ResourceKind.Work ? "Persona del team" : "Materiale o servizio";
        NameBox.Text = resource.Name;
        RoleBox.Text = resource.Role;
        RateBox.Text = resource.Rate.ToString("0.##", It);
        UnitsBox.Text = resource.MaxUnits.ToString("0.##", It);
        if (resource.Kind == ResourceKind.Material) MaterialChip.IsChecked = true;
        else WorkChip.IsChecked = true;
    }

    public ProjectResource? Result { get; private set; }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        try
        {
            DragMove();
        }
        catch
        {
            // ignored
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ErrorText.Text = "Il nome della risorsa è obbligatorio.";
            NameBox.Focus();
            return;
        }

        var rate = ParseDecimal(RateBox.Text, -1);
        if (rate < 0)
        {
            ErrorText.Text = "Inserisci una tariffa valida (maggiore o uguale a zero).";
            RateBox.Focus();
            return;
        }

        var units = ParseDecimal(UnitsBox.Text, 1);
        if (units <= 0)
        {
            ErrorText.Text = "Le unità disponibili devono essere maggiori di zero.";
            UnitsBox.Focus();
            return;
        }

        Result = new ProjectResource
        {
            Name = name,
            Role = RoleBox.Text.Trim(),
            Kind = MaterialChip.IsChecked == true ? ResourceKind.Material : ResourceKind.Work,
            Rate = rate,
            MaxUnits = (double)Math.Min(100m, units),
            AccentIndex = _resource?.AccentIndex ?? -1
        };

        DialogResult = true;
        Close();
    }

    private static decimal ParseDecimal(string value, decimal fallback)
    {
        value = (value ?? "").Trim().Replace("€", "").Trim();
        if (decimal.TryParse(value, NumberStyles.Number, It, out var result)) return result;
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result)) return result;
        return fallback;
    }
}
