using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Dialogs;
using AuroraPlan.Models;
using AuroraPlan.ViewModels;

namespace AuroraPlan.Views;

public partial class SuppliersView : UserControl
{
    private MainViewModel? Vm => DataContext as MainViewModel;
    private SupplierRowItem? Selected => SupplierList.SelectedItem as SupplierRowItem;
    private Supplier? Current => Vm?.Project.Suppliers.FirstOrDefault(s => s.Id == Selected?.Id);

    public SuppliersView() => InitializeComponent();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null) return;
        var dialog = new SupplierDialog(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.AddSupplier(dialog.Result);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        var current = Current;
        if (current == null || Vm == null) return;
        var dialog = new SupplierDialog(current) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        Vm.UpdateSupplier(current, dialog.Result);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var current = Current;
        if (current == null || Vm == null) return;
        var answer = MessageBox.Show(Window.GetWindow(this),
            $"Eliminare il fornitore \"{current.Name}\"? Gli ordini resteranno ma senza fornitore.",
            "Aurora Plan", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;
        Vm.DeleteSupplier(current);
    }
}
