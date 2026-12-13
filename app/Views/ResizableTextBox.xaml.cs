using System.Windows;
using System.Windows.Controls;

namespace AuroraPlan.Views;

/// <summary>Campo di testo multilinea ridimensionabile tramite GridSplitter.</summary>
public partial class ResizableTextBox : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(ResizableTextBox),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty FieldHeightProperty = DependencyProperty.Register(
        nameof(FieldHeight), typeof(double), typeof(ResizableTextBox),
        new PropertyMetadata(78.0, OnHeightChanged));

    public ResizableTextBox()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyHeight();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public double FieldHeight
    {
        get => (double)GetValue(FieldHeightProperty);
        set => SetValue(FieldHeightProperty, value);
    }

    private static void OnHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ResizableTextBox)d).ApplyHeight();

    private void ApplyHeight()
        => FieldRow.Height = new GridLength(Math.Max(48, FieldHeight));
}
