using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using SchoolDesk.Models;
using SchoolDesk.Services;

namespace SchoolDesk.Views;

public partial class GradebookWindow : UserControl
{
    private readonly GradeService _service = new();
    private readonly ObservableCollection<GradeEntry> _visibleGrades = [];
    private readonly List<GradeEntry> _grades;
    private readonly List<string> _subjects;

    public GradebookWindow()
    {
        InitializeComponent();
        _grades = _service.Load();
        _subjects = new SubjectService().Load()
            .Concat(new DocumentService().GetSubjectsWithDocuments())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(subject => subject, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        GradesList.ItemsSource = _visibleGrades;
        foreach (var subject in _grades.Select(grade => grade.Subject)
                     .Concat(_subjects)
                     .Distinct(StringComparer.CurrentCultureIgnoreCase)
                     .OrderBy(subject => subject, StringComparer.CurrentCultureIgnoreCase))
            SubjectFilterBox.Items.Add(new ComboBoxItem { Content = subject });
        SubjectFilterBox.SelectedIndex = 0;
        RefreshGrades();
        StatusText.Text = "Les notes sont conservées sur cet appareil.";
    }

    private string? SelectedSubject =>
        SubjectFilterBox.SelectedItem is ComboBoxItem { Content: string subject } &&
        subject != "Toutes les matières"
            ? subject
            : null;

    private void Filter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (GradesList is not null)
            RefreshGrades();
    }

    private void RefreshGrades()
    {
        var subject = SelectedSubject;
        var grades = _grades.Where(grade => subject is null ||
                string.Equals(grade.Subject, subject, StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(grade => grade.Date)
            .ThenBy(grade => grade.Subject, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        _visibleGrades.Clear();
        foreach (var grade in grades)
            _visibleGrades.Add(grade);

        var average = GradeService.CalculateAverage(grades);
        AverageText.Text = average?.ToString("0.00", CultureInfo.GetCultureInfo("fr-FR")) ?? "—";
        CountText.Text = grades.Count == 1 ? "1 note" : $"{grades.Count} notes";
        EmptyState.Visibility = grades.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _grades.Count == 0
            ? "Ajoute une évaluation pour commencer ton relevé."
            : "Aucune note enregistrée pour cette matière.";
        DeleteButton.Visibility = GradesList.SelectedItem is GradeEntry ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Grade_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        DeleteButton.Visibility = GradesList.SelectedItem is GradeEntry ? Visibility.Visible : Visibility.Collapsed;

    private void NewGrade_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "Ajouter une note",
            Owner = Window.GetWindow(this),
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            Background = (System.Windows.Media.Brush)FindResource("WindowBrush"),
            Foreground = (System.Windows.Media.Brush)FindResource("TextBrush")
        };
        var content = new StackPanel { Margin = new Thickness(22) };
        var title = new TextBox { MinHeight = 36, Margin = new Thickness(0, 5, 0, 12) };
        var subject = new ComboBox
        {
            IsEditable = true,
            ItemsSource = _subjects,
            MinHeight = 36,
            Margin = new Thickness(0, 5, 0, 12)
        };
        var score = new TextBox { Text = "0", MinHeight = 36, Margin = new Thickness(0, 5, 0, 12) };
        var maximum = new TextBox { Text = "20", MinHeight = 36, Margin = new Thickness(0, 5, 0, 12) };
        var coefficient = new TextBox { Text = "1", MinHeight = 36, Margin = new Thickness(0, 5, 0, 12) };
        var date = new DatePicker { SelectedDate = DateTime.Today, MinHeight = 36, Margin = new Thickness(0, 5, 0, 12) };
        var comment = new TextBox { MinHeight = 60, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 12) };

        AddField(content, "Évaluation", title);
        AddField(content, "Matière", subject);
        var scores = new Grid();
        scores.ColumnDefinitions.Add(new ColumnDefinition());
        scores.ColumnDefinitions.Add(new ColumnDefinition());
        scores.ColumnDefinitions.Add(new ColumnDefinition());
        var scorePanel = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        AddField(scorePanel, "Note obtenue", score);
        var maxPanel = new StackPanel { Margin = new Thickness(4, 0, 4, 0) };
        AddField(maxPanel, "Sur", maximum);
        var coefficientPanel = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
        AddField(coefficientPanel, "Coefficient", coefficient);
        Grid.SetColumn(maxPanel, 1);
        Grid.SetColumn(coefficientPanel, 2);
        scores.Children.Add(scorePanel);
        scores.Children.Add(maxPanel);
        scores.Children.Add(coefficientPanel);
        content.Children.Add(scores);
        AddField(content, "Date", date);
        AddField(content, "Commentaire (facultatif)", comment);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Annuler", IsCancel = true, Margin = new Thickness(0, 0, 8, 0) };
        var save = new Button
        {
            Content = "Ajouter",
            IsDefault = true,
            Style = (Style)FindResource("PrimaryButtonStyle")
        };
        save.Click += (_, _) =>
        {
            var culture = CultureInfo.GetCultureInfo("fr-FR");
            if (string.IsNullOrWhiteSpace(title.Text) ||
                string.IsNullOrWhiteSpace(subject.Text) ||
                !double.TryParse(score.Text, NumberStyles.Number, culture, out var scoreValue) ||
                !double.TryParse(maximum.Text, NumberStyles.Number, culture, out var maximumValue) ||
                !double.TryParse(coefficient.Text, NumberStyles.Number, culture, out var coefficientValue) ||
                date.SelectedDate is not DateTime gradeDate ||
                scoreValue < 0 || maximumValue <= 0 || scoreValue > maximumValue || coefficientValue <= 0)
            {
                MessageBox.Show(
                    "Saisis un intitulé et une matière, puis une note comprise dans son barème et un coefficient supérieur à zéro.",
                    "Vérifie la note",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var entry = new GradeEntry
            {
                Subject = subject.Text.Trim(),
                Title = title.Text.Trim(),
                Score = scoreValue,
                MaximumScore = maximumValue,
                Coefficient = coefficientValue,
                Date = gradeDate.Date,
                Comment = comment.Text.Trim()
            };
            _grades.Add(entry);
            try
            {
                _service.Save(_grades);
                if (!_subjects.Contains(entry.Subject, StringComparer.CurrentCultureIgnoreCase))
                    _subjects.Add(entry.Subject);
                RefreshSubjectFilter(entry.Subject);
                dialog.DialogResult = true;
                if (Window.GetWindow(this) is MainWindow main)
                    main.RefreshDashboardData();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                _grades.Remove(entry);
                MessageBox.Show($"Impossible d'enregistrer la note : {ex.Message}", "SchoolDesk",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        content.Children.Add(buttons);
        dialog.Content = content;
        if (dialog.ShowDialog() == true)
        {
            RefreshGrades();
            StatusText.Text = "Note enregistrée localement.";
        }
    }

    private static void AddField(Panel parent, string label, Control control)
    {
        parent.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("MutedBrush")
        });
        parent.Children.Add(control);
    }

    private void RefreshSubjectFilter(string subject)
    {
        var existing = SubjectFilterBox.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Content?.ToString(), subject, StringComparison.CurrentCultureIgnoreCase));
        if (existing is null)
        {
            existing = new ComboBoxItem { Content = subject };
            SubjectFilterBox.Items.Add(existing);
        }
        SubjectFilterBox.SelectedItem = existing;
    }

    private void DeleteGrade_Click(object sender, RoutedEventArgs e)
    {
        if (GradesList.SelectedItem is not GradeEntry grade)
            return;
        if (MessageBox.Show($"Supprimer la note « {grade.Title} » en {grade.Subject} ?",
                "Supprimer la note", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        _grades.Remove(grade);
        try
        {
            _service.Save(_grades);
            RefreshGrades();
            StatusText.Text = "Note supprimée.";
            if (Window.GetWindow(this) is MainWindow main)
                main.RefreshDashboardData();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _grades.Add(grade);
            MessageBox.Show($"Impossible de supprimer la note : {ex.Message}", "SchoolDesk",
                MessageBoxButton.OK, MessageBoxImage.Error);
            RefreshGrades();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main)
            main.ShowDashboard();
    }
}
