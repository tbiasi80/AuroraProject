using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using AuroraPlan.Models;
using AuroraPlan.Services;
using AuroraPlan.ViewModels;
using Microsoft.Win32;

namespace AuroraPlan.Views;

public partial class CharterView : UserControl, IProjectPage
{
    private Project? _project;
    private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(30, 41, 51));
    private static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(25, 110, 120));
    private static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(96, 112, 122));
    private static readonly Brush Grid = new SolidColorBrush(Color.FromRgb(214, 224, 229));

    private MainViewModel? Vm => DataContext as MainViewModel;
    private MainWindow? Host => Window.GetWindow(this) as MainWindow;
    private ProjectCharter? Charter => Vm?.Project.Charter ?? _project?.Charter;

    public CharterView()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdatePreview();
    }

    public void AttachProject(Project project)
    {
        _project = project;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        var charter = Charter;
        if (charter == null) return;
        Preview.Document = BuildDocument(charter);
    }

    private static FlowDocument BuildDocument(ProjectCharter charter)
    {
        var doc = new FlowDocument
        {
            Background = Brushes.White,
            Foreground = Ink,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 9.5,
            ColumnWidth = 793.7 - 92,
            PageWidth = 793.7,
            PageHeight = 1122.5,
            PagePadding = new Thickness(46)
        };

        doc.Blocks.Add(new Paragraph(new Run(CharterDocumentBuilder.DocumentTitle))
        {
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = Accent,
            Margin = new Thickness(0, 0, 0, 2)
        });
        doc.Blocks.Add(new Paragraph(new Run(CharterDocumentBuilder.DocumentSubtitle))
        {
            FontSize = 8.5,
            Foreground = Muted,
            Margin = new Thickness(0, 0, 0, 12),
            BorderBrush = Grid,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 0, 8)
        });

        foreach (var block in CharterDocumentBuilder.Build(charter))
        {
            doc.Blocks.Add(new Paragraph(new Run(block.Title))
            {
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = Accent,
                Margin = new Thickness(0, 10, 0, 5),
                KeepWithNext = true
            });

            if (block.HasTable)
            {
                doc.Blocks.Add(BuildTable(block.Table));
                continue;
            }

            foreach (var line in block.Lines)
                doc.Blocks.Add(new Paragraph(new Run(line))
                {
                    Margin = new Thickness(line.StartsWith("    ", StringComparison.Ordinal) ? 10 : 0, 0, 0, 3),
                    Foreground = Ink,
                    KeepTogether = true
                });
        }

        return doc;
    }

    private static Table BuildTable(List<string[]> rows)
    {
        var fourColumns = rows.Any(r => r.Length > 2);
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = Grid,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 8)
        };

        var ratios = fourColumns ? new[] { 1.0, 1.35, 1.0, 1.0 } : new[] { 1.0, 2.0 };
        foreach (var ratio in ratios)
            table.Columns.Add(new TableColumn { Width = new GridLength(ratio, GridUnitType.Star) });

        var group = new TableRowGroup();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = new TableRow();
            for (var c = 0; c < ratios.Length; c++)
            {
                var value = c < rows[i].Length ? rows[i][c] : "";
                var cell = new TableCell
                {
                    BorderBrush = Grid,
                    BorderThickness = new Thickness(0, 1, 1, 1),
                    Padding = new Thickness(5, 3, 5, 3)
                };
                cell.Blocks.Add(new Paragraph(new Run(value))
                {
                    Margin = new Thickness(0),
                    FontSize = 9,
                    FontWeight = i == 0 ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = i == 0 ? Accent : Ink
                });
                row.Cells.Add(cell);
            }
            group.Rows.Add(row);
        }
        table.RowGroups.Add(group);
        return table;
    }

    private void Editor_LostFocus(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not TextBox) return;
        Vm?.MarkDirty();
        Dispatcher.BeginInvoke(new Action(UpdatePreview));
    }

    private void Fill_Click(object sender, RoutedEventArgs e)
    {
        var charter = Charter;
        var vm = Vm;
        if (charter == null || vm == null) return;
        charter.FillFromProject(vm.Project);
        vm.MarkDirty();
        UpdatePreview();
        Host?.ShowToast("Charter compilato con i dati del progetto");
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        UpdatePreview();
        Host?.ShowToast("Anteprima aggiornata");
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (Preview.Document == null) return;
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        var paginator = ((IDocumentPaginatorSource)Preview.Document).DocumentPaginator;
        dialog.PrintDocument(paginator, "Project Charter");
    }

    private void ExportWord_Click(object sender, RoutedEventArgs e)
    {
        var charter = Charter;
        if (charter == null) return;
        var safeName = string.Concat(charter.DisplayName
            .Select(ch => System.IO.Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
        var dialog = new SaveFileDialog
        {
            Filter = "Documento Word (*.docx)|*.docx",
            FileName = $"Project Charter - {safeName}.docx"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            CharterDocxExporter.Export(charter, dialog.FileName);
            Host?.ShowToast("Documento Word esportato");
        }
        catch (Exception ex)
        {
            Host?.ShowToast("Errore durante l'esportazione Word: " + ex.Message);
        }
    }

    private void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        var charter = Charter;
        if (charter == null) return;
        var safeName = string.Concat(charter.DisplayName
            .Select(ch => System.IO.Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
        var dialog = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = $"Project Charter - {safeName}.pdf"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            CharterPdfExporter.Export(charter, dialog.FileName);
            Host?.ShowToast("PDF esportato");
        }
        catch (Exception ex)
        {
            Host?.ShowToast("Errore durante l'esportazione PDF: " + ex.Message);
        }
    }
}
