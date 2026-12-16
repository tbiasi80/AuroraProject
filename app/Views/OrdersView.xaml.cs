using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class OrdersView : UserControl
{
    private MainViewModel? Vm => DataContext as MainViewModel;
    private OrderRowItem? Selected => OrderList.SelectedItem as OrderRowItem;
    private PurchaseOrder? Current => Vm?.Project.Orders.FirstOrDefault(o => o.Id == Selected?.Id);

    public OrdersView() => InitializeComponent();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null) return;
        var dialog = new OrderDialog(Vm.Project, null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.AddOrder(dialog.Result);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        var current = Current;
        if (current == null || Vm == null) return;
        var dialog = new OrderDialog(Vm.Project, current) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.UpdateOrder(current, dialog.Result);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var current = Current;
        if (current == null || Vm == null) return;
        var answer = MessageBox.Show(Window.GetWindow(this),
            $"Eliminare l'ordine \"{current.Name}\"?",
            "Aurora Plan", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;
        Vm.DeleteOrder(current);
    }
}
