using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SchoolDesk.Views;

public partial class DocumentMetadataDialog : Window
{
    public DocumentMetadataDialog(IEnumerable<string> subjects, string name)
    {
        InitializeComponent();
        NameBox.Text = name;
        SubjectBox.ItemsSource = subjects.ToList();
        TypeBox.ItemsSource = new[] { "Cours", "Devoir", "Évaluation", "DM" };
        NameBox.TextChanged += (_, _) => UpdateSaveState();
        SubjectBox.SelectionChanged += (_, _) => UpdateSaveState();
        SubjectBox.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => UpdateSaveState()));
        TypeBox.SelectionChanged += (_, _) => UpdateSaveState();
    }

    public string DocumentName => NameBox.Text.Trim();
    public string Subject => SubjectBox.Text.Trim();
    public string DocumentType => TypeBox.SelectedItem?.ToString() ?? string.Empty;

    private void UpdateSaveState() =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text) &&
                               !string.IsNullOrWhiteSpace(SubjectBox.Text) &&
                               TypeBox.SelectedItem is not null;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveButton.IsEnabled)
            return;
        DialogResult = true;
    }
}
