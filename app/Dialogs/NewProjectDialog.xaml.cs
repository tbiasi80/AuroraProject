using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace AuroraPlan.Dialogs;

public partial class NewProjectDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public NewProjectDialog(string suggestedName)
    {
        InitializeComponent();
        NameBox.Text = suggestedName;
        DateBox.Text = DateTime.Today.ToString("dd/MM/yyyy", It);
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    public string ProjectName { get; private set; } = "Nuovo progetto";
    public DateTime StartDate { get; private set; } = DateTime.Today;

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

        var text = DateBox.Text.Trim();
        if (!DateTime.TryParse(text, It, DateTimeStyles.None, out var date) &&
            !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            ErrorText.Text = "La data di inizio non è valida. Usa il formato gg/mm/aaaa.";
            DateBox.Focus();
            return;
        }

        ProjectName = name;
        StartDate = date.Date;
        DialogResult = true;
        Close();
    }
}
