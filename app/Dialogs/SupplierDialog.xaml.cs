using System.Globalization;
using System.Windows;
using System.Windows.Input;
using AuroraPlan.Models;

namespace AuroraPlan.Dialogs;

public partial class SupplierDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly Supplier? _supplier;

    public SupplierDialog(Supplier? supplier)
    {
        InitializeComponent();
        _supplier = supplier;
        if (supplier == null)
        {
            NameBox.Focus();
            return;
        }
        TitleText.Text = "Modifica fornitore";
        NameBox.Text = supplier.Name;
        ContactBox.Text = supplier.Contact;
        CategoryBox.Text = supplier.Category;
        LeadBox.Text = supplier.DefaultLeadTimeDays.ToString(It);
        NotesBox.Text = supplier.Notes;
    }

    public Supplier? Result { get; private set; }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        try { DragMove(); } catch { /* ignored */ }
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
            ErrorText.Text = "Il nome del fornitore è obbligatorio.";
            NameBox.Focus();
            return;
        }
        if (!int.TryParse(LeadBox.Text, NumberStyles.Integer, It, out var lead) || lead < 0)
        {
            ErrorText.Text = "Inserisci un lead time valido (giorni).";
            LeadBox.Focus();
            return;
        }

        Result = new Supplier
        {
            Id = _supplier?.Id ?? 0,
            Name = name,
            Contact = ContactBox.Text.Trim(),
            Category = CategoryBox.Text.Trim(),
            DefaultLeadTimeDays = lead,
            Notes = NotesBox.Text.Trim()
        };
        DialogResult = true;
        Close();
    }
}
