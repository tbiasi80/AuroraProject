using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AuroraPlan.Models;

namespace AuroraPlan.Dialogs;

public sealed class TaskChoice
{
    public ProjectTask Task { get; init; } = new();
    public string Label { get; init; } = "";
    public bool IsSelected { get; set; }
}

public partial class OrderDialog : Window
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly PurchaseOrder? _order;
    private readonly List<TaskChoice> _choices = new();

    public OrderDialog(Project project, PurchaseOrder? order)
    {
        InitializeComponent();
        _order = order;
        SupplierBox.ItemsSource = project.Suppliers;
        if (project.Suppliers.Count > 0) SupplierBox.SelectedIndex = 0;

        foreach (var task in project.Tasks
                     .Where(t => t.Kind != TaskKind.Summary && t.Children.Count == 0)
                     .OrderBy(t => t.Wbs))
            _choices.Add(new TaskChoice
            {
                Task = task,
                Label = $"{task.Wbs}  {task.Name}",
                IsSelected = order?.TaskIds.Contains(task.Id) ?? false
            });
        TaskList.ItemsSource = _choices;

        if (order == null)
        {
            OrderDateBox.SelectedDate = DateTime.Today;
            NameBox.Focus();
            return;
        }

        TitleText.Text = "Modifica ordine";
        NameBox.Text = order.Name;
        SupplierBox.SelectedItem = project.Suppliers.FirstOrDefault(s => s.Id == order.SupplierId);
        OrderDateBox.SelectedDate = order.OrderDate;
        LeadBox.Text = order.LeadTimeDays.ToString(It);
        QuantityBox.Text = order.Quantity.ToString("0.##", It);
        CostBox.Text = order.UnitCost.ToString("0.##", It);
        DeliveryBox.SelectedDate = order.ActualDeliveryDate;
        StatusBox.SelectedIndex = order.Status switch
        {
            OrderStatus.Delivered => 1,
            OrderStatus.Delayed => 2,
            _ => 0
        };
    }

    public PurchaseOrder? Result { get; private set; }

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
        var supplier = SupplierBox.SelectedItem as Supplier;
        if (name.Length == 0)
        {
            ErrorText.Text = "La descrizione dell'ordine è obbligatoria.";
            NameBox.Focus();
            return;
        }
        if (supplier == null)
        {
            ErrorText.Text = "Seleziona un fornitore (prima crealo nell'anagrafica).";
            SupplierBox.Focus();
            return;
        }
        if (!int.TryParse(LeadBox.Text, NumberStyles.Integer, It, out var lead) || lead < 0)
        {
            ErrorText.Text = "Inserisci un lead time valido.";
            LeadBox.Focus();
            return;
        }
        if (!double.TryParse(QuantityBox.Text, NumberStyles.Float, It, out var quantity) || quantity <= 0)
        {
            ErrorText.Text = "Inserisci una quantità valida.";
            QuantityBox.Focus();
            return;
        }
        if (!decimal.TryParse(CostBox.Text, NumberStyles.Float, It, out var cost) || cost < 0)
        {
            ErrorText.Text = "Inserisci un costo unitario valido.";
            CostBox.Focus();
            return;
        }

        var status = StatusBox.SelectedIndex switch
        {
            1 => OrderStatus.Delivered,
            2 => OrderStatus.Delayed,
            _ => OrderStatus.Ordered
        };
        var delivery = status == OrderStatus.Delivered ? DeliveryBox.SelectedDate : null;

        Result = new PurchaseOrder
        {
            Id = _order?.Id ?? 0,
            Name = name,
            SupplierId = supplier.Id,
            OrderDate = OrderDateBox.SelectedDate ?? DateTime.Today,
            LeadTimeDays = lead,
            Quantity = quantity,
            UnitCost = cost,
            Status = status,
            ActualDeliveryDate = delivery,
            TaskIds = _choices.Where(c => c.IsSelected).Select(c => c.Task.Id).ToList()
        };
        DialogResult = true;
        Close();
    }
}
