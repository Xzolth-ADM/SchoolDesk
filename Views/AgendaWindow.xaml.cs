using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using SchoolDesk.Models;
using SchoolDesk.Services;

namespace SchoolDesk.Views;

public partial class AgendaWindow : UserControl
{
    private readonly AgendaService _service = new();
    private readonly SubjectService _subjects = new();
    private readonly ObservableCollection<AgendaItem> _visible = [];
    private readonly List<AgendaItem> _all;
    private string _viewMode = "Jour";
    public AgendaWindow()
    {
        InitializeComponent();
        _all = _service.Load();
        AgendaList.ItemsSource = _visible;
        CollectionViewSource.GetDefaultView(_visible).GroupDescriptions
            .Add(new PropertyGroupDescription(nameof(AgendaItem.DueDate)));
        SubjectBox.ItemsSource = _subjects.Load()
            .Concat(new DocumentService().GetSubjectsWithDocuments())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(subject => subject, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        SubjectBox.SelectedIndex = -1;
        foreach (var subject in SubjectBox.ItemsSource.Cast<string>())
            SubjectFilterBox.Items.Add(new ComboBoxItem { Content = subject });
        SubjectFilterBox.SelectedIndex = 0;
        DayPicker.SelectedDate = DateTime.Today;
        DueDatePicker.SelectedDate = DateTime.Today;
        RefreshDay();
    }
    private void DayPicker_Changed(object sender, SelectionChangedEventArgs e) => RefreshDay();

    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => RefreshDay();

    private void Search_Changed(object sender, TextChangedEventArgs e) => RefreshDay();

    private void Today_Click(object sender, RoutedEventArgs e) => DayPicker.SelectedDate = DateTime.Today;

    private void MoveRange_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string direction } ||
            !int.TryParse(direction, CultureInfo.InvariantCulture, out var offset) ||
            DayPicker.SelectedDate is not DateTime day)
            return;

        var date = _viewMode switch
        {
            "Semaine" => day.AddDays(offset * 7),
            "Mois" => day.AddMonths(offset),
            _ => day.AddDays(offset)
        };
        DayPicker.SelectedDate = date;
    }

    private void View_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ViewBox?.SelectedItem is ComboBoxItem { Content: string mode })
        {
            _viewMode = mode;
            RefreshDay();
        }
    }

    private void RefreshDay()
    {
        if (DayPicker is null || DayPicker.SelectedDate is not DateTime day) return;
        var rangeStart = _viewMode switch
        {
            "Semaine" => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            "Mois" => new DateTime(day.Year, day.Month, 1),
            _ => day.Date
        };
        var rangeEnd = _viewMode switch
        {
            "Semaine" => rangeStart.AddDays(7),
            "Mois" => rangeStart.AddMonths(1),
            _ => rangeStart.AddDays(1)
        };
        var selectedSubject = SubjectFilterBox.SelectedItem is ComboBoxItem { Content: string subject } &&
                              subject != "Toutes les matières"
            ? subject
            : null;
        var status = (StatusFilterBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
        var query = SearchBox?.Text.Trim();
        var items = _all
            .Where(item => item.DueDate.Date >= rangeStart && item.DueDate.Date < rangeEnd)
            .Where(item => selectedSubject is null ||
                           string.Equals(item.Subject, selectedSubject, StringComparison.CurrentCultureIgnoreCase))
            .Where(item => status switch
            {
                "À faire" => !item.IsDone,
                "Terminées" => item.IsDone,
                _ => true
            })
            .Where(item => string.IsNullOrWhiteSpace(query) ||
                           item.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                           item.Subject.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                           item.Type.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                           item.Description.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(x => x.DueDate.Date)
            .ThenBy(x => x.DueTime ?? TimeOnly.MinValue)
            .ToList();
        _visible.Clear();
        foreach (var item in items)
            _visible.Add(item);
        var rangeLabel = _viewMode switch
        {
            "Semaine" => $"{rangeStart.ToString("d MMM", CultureInfo.GetCultureInfo("fr-FR"))} – {rangeEnd.AddDays(-1).ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}",
            "Mois" => rangeStart.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR")),
            _ => rangeStart.ToString("dddd d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))
        };
        RangeText.Text = $"{rangeLabel} · {items.Count(x => !x.IsDone)} à faire · {items.Count(x => x.IsDone)} terminée(s)";
        EmptyState.Visibility = _visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NewTask_Click(object sender, RoutedEventArgs e)
    {
        NewTaskPanel.Visibility = Visibility.Visible;
        TitleBox.Focus();
    }

    private void CancelNewTask_Click(object sender, RoutedEventArgs e)
    {
        NewTaskPanel.Visibility = Visibility.Collapsed;
        TitleBox.Clear();
        DescriptionBox.Clear();
        TimeBox.Clear();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleBox.Text)) { MessageBox.Show("Saisis un intitulé."); return; }
        if (DueDatePicker.SelectedDate is not DateTime date) { MessageBox.Show("Choisis une date."); return; }
        TimeOnly? dueTime = null;
        if (!string.IsNullOrWhiteSpace(TimeBox.Text))
        {
            if (!TimeOnly.TryParseExact(TimeBox.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
            {
                MessageBox.Show("L'heure doit respecter le format HH:mm, ou rester vide.");
                return;
            }
            dueTime = parsedTime;
        }
        var now = DateTime.Now;
        var item = new AgendaItem
        {
            Title = TitleBox.Text.Trim(),
            Type = (TypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Devoir",
            Subject = SubjectBox.SelectedItem?.ToString() ?? "",
            DueDate = date.Date,
            DueTime = dueTime,
            Description = DescriptionBox.Text.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        _all.Add(item);
        if (Save())
        {
            TitleBox.Clear();
            DescriptionBox.Clear();
            TimeBox.Clear();
            NewTaskPanel.Visibility = Visibility.Collapsed;
            DayPicker.SelectedDate = date.Date;
            RefreshDay();
        }
        else
        {
            _all.Remove(item);
        }
    }
    private void Done_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (sender is FrameworkElement { DataContext: AgendaItem item }) item.UpdatedAt = DateTime.Now;
        if (Save()) RefreshDay();
    }
    private void DeleteItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: AgendaItem item }) DeleteItem(item);
    }

    private void DeleteItem(AgendaItem item)
    {
        if (MessageBox.Show($"Supprimer « {item.Title} » ?", "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        _all.Remove(item);
        if (!Save()) _all.Add(item);
        RefreshDay();
    }
    private bool Save()
    {
        try
        {
            _service.Save(_all);
            if (Window.GetWindow(this) is MainWindow main)
            {
                main.RefreshAgendaCounters();
                main.RefreshDashboardData();
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Enregistrement impossible : {ex.Message}", "SchoolDesk", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }
    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main) main.ShowSettings();
    }

    public void ReloadSubjects()
    {
        var selected = SubjectBox.SelectedItem?.ToString();
        var subjects = _subjects.Load()
            .Concat(new DocumentService().GetSubjectsWithDocuments())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        SubjectBox.ItemsSource = subjects;
        SubjectBox.SelectedItem = subjects.FirstOrDefault(subject => subject == selected);
        if (SubjectBox.SelectedIndex < 0) SubjectBox.SelectedIndex = 0;

        var selectedFilter = (SubjectFilterBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
        SubjectFilterBox.Items.Clear();
        SubjectFilterBox.Items.Add(new ComboBoxItem { Content = "Toutes les matières" });
        foreach (var subject in subjects)
            SubjectFilterBox.Items.Add(new ComboBoxItem { Content = subject });
        SubjectFilterBox.SelectedIndex = Math.Max(0, SubjectFilterBox.Items
            .OfType<ComboBoxItem>()
            .ToList()
            .FindIndex(item => item.Content?.ToString() == selectedFilter));
        RefreshDay();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow main) main.ShowDashboard();
    }
}
