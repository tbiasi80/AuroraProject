using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using AuroraPlan.Models;

namespace AuroraPlan.Views;

public partial class CalendarPage : UserControl, IProjectPage
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public CalendarPage()
    {
        InitializeComponent();
        UpdateMonthLabel();
    }

    public void AttachProject(Project project)
    {
        Calendar.SetProject(project);
    }

    private void UpdateMonthLabel()
    {
        if (MonthLabel == null) return;
        MonthLabel.Text = _month.ToString("MMMM yyyy", It).ToUpperInvariant().Replace(".", "");
        Calendar.Month = _month;
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.AddMonths(-1);
        UpdateMonthLabel();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.AddMonths(1);
        UpdateMonthLabel();
    }

    private void Today_Click(object sender, RoutedEventArgs e)
    {
        _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        UpdateMonthLabel();
    }
}
