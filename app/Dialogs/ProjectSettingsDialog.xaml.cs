using System.Globalization;
using System.Windows;
using System.Windows.Input;
using AuroraPlan.Models;

namespace AuroraPlan.Dialogs;

public partial class ProjectSettingsDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public ProjectSettingsDialog(Project project)
    {
        InitializeComponent();
        NameBox.Text = project.Name;
        DescriptionBox.Text = project.Description;
        StartBox.Text = project.StartDate.ToString("dd/MM/yyyy", It);
        HoursBox.Text = project.HoursPerDay.ToString("0.#", It);
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string ProjectName { get; private set; } = "";
    public string Description { get; private set; } = "";
    public DateTime StartDate { get; private set; } = DateTime.Today;
    public double HoursPerDay { get; private set; } = 8;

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

    private void NameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Save_Click(sender, new RoutedEventArgs());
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
            ErrorText.Text = "Il nome del progetto è obbligatorio.";
            NameBox.Focus();
            return;
        }

        var text = StartBox.Text.Trim();
        if (!DateTime.TryParse(text, It, DateTimeStyles.None, out var date) &&
            !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            ErrorText.Text = "La data di inizio non è valida. Usa il formato gg/mm/aaaa.";
            StartBox.Focus();
            return;
        }

        if (!double.TryParse(HoursBox.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var hours) ||
            hours < 1 || hours > 24)
        {
            ErrorText.Text = "Le ore giornaliere devono essere un numero tra 1 e 24.";
            HoursBox.Focus();
            return;
        }

        ProjectName = name;
        Description = DescriptionBox.Text.Trim();
        StartDate = date.Date;
        HoursPerDay = hours;
        DialogResult = true;
        Close();
    }
}
