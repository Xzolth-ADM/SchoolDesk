using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SchoolDesk.Models;
using SchoolDesk.Services;
using SchoolDesk.Views;
using SchoolDesk.Controls;

namespace SchoolDesk;

public partial class MainWindow : Window
{
    private SchedulerService _scheduler;
    private ScheduleRepository _scheduleRepository;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Dictionary<string, UserControl> _pages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Button Button, TextBlock Label, SvgIcon Icon)> _navigation = new(StringComparer.Ordinal);
    private readonly object _dashboardPage;
    private string _currentPage = "dashboard";
    private string _previousPage = "dashboard";
    private bool _navigationCollapsed;
    // Référence fixe demandée : le mercredi 11 novembre 2026 est une semaine A.
    private readonly WeekConfiguration _configuration = new()
    {
        ReferenceDate = new DateOnly(2026, 11, 11),
        ReferenceWeek = "A"
    };
    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");

    public MainWindow()
    {
        InitializeComponent();
        _dashboardPage = PageHost.Content;
        ConfigureNavigation();
        SetNavigationSelection(_currentPage);
        _scheduleRepository = new ScheduleRepository();
        _scheduler = new SchedulerService(_scheduleRepository, new WeekResolver());
        _timer.Tick += (_, _) => RefreshDashboard();
        SourceInitialized += (_, _) => AppearanceService.SetNativeBackdropAvailable(
            WindowBackdropService.TryApply(this, AppearanceService.Current.Theme == "Dark"));
        Loaded += (_, _) => { RefreshTaskCounters(); RefreshDashboard(); RefreshDashboardData(); _timer.Start(); };
        StateChanged += (_, _) => { if (WindowState == WindowState.Normal) RefreshDashboard(); };
    }

    private void RefreshDashboard()
    {
        var now = DateTime.Now;
        DateText.Text = now.ToString("dddd d MMMM yyyy", FrenchCulture);
        ClockText.Text = now.ToString("HH:mm:ss", FrenchCulture);

        var result = _scheduler.Evaluate(now, _configuration);
        DashboardPrimaryButton.Content = _scheduleRepository.HasEntries
            ? "Ouvrir l’agenda"
            : "Configurer mon emploi du temps";
        WeekText.Text = result.Week == "?" ? "Semaine indisponible" : $"Semaine {result.Week} · alternance automatique";
        StateText.Text = result.Message.ToUpper(FrenchCulture);

        if (result.State == ScheduleState.InProgress && result.Current is not null)
        {
            CurrentTitle.Text = result.Current.Title;
            CurrentDetails.Text = FormatDetails(result.Current);
            RemainingText.Text = FormatDuration(result.Remaining);
        }
        else
        {
            CurrentTitle.Text = result.State switch
            {
                ScheduleState.Transition => "Changement de salle",
                ScheduleState.Free => "Temps libre",
                ScheduleState.BeforeFirstEvent => "En attente du premier cours",
                ScheduleState.Finished => "C'est terminé pour aujourd'hui",
                _ => "Configure ton emploi du temps"
            };
            CurrentDetails.Text = result.Next is null ? result.Message : $"Prochain : {result.Next.Title} à {result.Next.Start:HH\\:mm}";
            RemainingText.Text = FormatDuration(result.Remaining);
        }

        if (result.NextLesson is not null && result.NextLessonDateTime is not null)
        {
            var lesson = result.NextLesson;
            var lessonDate = result.NextLessonDateTime.Value;
            NextTitle.Text = lesson.Title;
            var dayLabel = lessonDate.Date == now.Date
                ? "Aujourd'hui"
                : lessonDate.ToString("dddd d MMMM", FrenchCulture);
            NextDetails.Text = $"{dayLabel} · {lesson.Start:HH\\:mm} – {lesson.End:HH\\:mm}" +
                (string.IsNullOrWhiteSpace(lesson.Room) ? "" : $"\nSalle : {lesson.Room}") +
                (string.IsNullOrWhiteSpace(lesson.Teacher) ? "" : $"\nProfesseur : {lesson.Teacher}");
            var untilLesson = lessonDate - now;
            NextCountdown.Text = untilLesson <= TimeSpan.Zero
                ? "Le cours commence maintenant"
                : $"Dans {FormatDuration(untilLesson)}";
        }
        else
        {
            NextTitle.Text = "Aucun cours trouvé";
            NextDetails.Text = "Vérifie la configuration de ton emploi du temps.";
            NextCountdown.Text = "";
        }
    }

    private static string FormatDetails(ScheduleEntry entry) =>
        $"{entry.Start:HH\\:mm} – {entry.End:HH\\:mm}" +
        (string.IsNullOrWhiteSpace(entry.Room) ? "" : $"  •  {entry.Room}") +
        (string.IsNullOrWhiteSpace(entry.Teacher) ? "" : $"  •  {entry.Teacher}");

    private static string FormatDuration(TimeSpan? duration) => duration is null
        ? "--:--"
        : $"{Math.Max(0, (int)duration.Value.TotalHours):00}:{Math.Max(0, duration.Value.Minutes):00}";

    public void RefreshTaskCounters()
    {
        try
        {
            var items = new AgendaService().Load();
            TodoCountText.Text = items.Count(x => !x.IsDone).ToString(CultureInfo.InvariantCulture);
            DoneCountText.Text = items.Count(x => x.IsDone).ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            TodoCountText.Text = "!";
            DoneCountText.Text = "!";
            TodoCountText.ToolTip = DoneCountText.ToolTip = $"Impossible de lire l'agenda : {ex.Message}";
        }
    }

    private async void OpenAgenda_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("agenda");
    }

    private async void DashboardPrimary_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync(_scheduleRepository.HasEntries ? "agenda" : "settings");
    }

    private async void OpenEditor_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("editor");
    }

    private async void OpenExplorer_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("explorer");
    }

    private async void OpenNotes_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("notes");
    }

    private async void OpenGrades_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("grades");
    }

    private async void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        await NavigateToPageAsync("settings");
    }

    private async void Dashboard_Click(object sender, RoutedEventArgs e) => await NavigateToPageAsync("dashboard");

    public async void ShowSettings() => await NavigateToPageAsync("settings");

    public async void ShowDashboard() => await NavigateToPageAsync("dashboard");

    public async void NavigateBack() => await NavigateToPageAsync(_previousPage);

    private void CollapseNav_Click(object sender, RoutedEventArgs e)
    {
        _navigationCollapsed = !_navigationCollapsed;
        ApplyNavigationLayout();
    }

    private void ApplyNavigationLayout()
    {
        NavigationColumn.Width = new GridLength(_navigationCollapsed ? 82 : 264);
        BrandMark.Visibility = Visibility.Visible;
        BrandTitle.Visibility = _navigationCollapsed ? Visibility.Collapsed : Visibility.Visible;
        BrandSubtitle.Visibility = _navigationCollapsed ? Visibility.Collapsed : Visibility.Visible;
        LocalDataText.Visibility = _navigationCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ReduceLabel.Visibility = _navigationCollapsed ? Visibility.Collapsed : Visibility.Visible;
        CollapseNavButton.ToolTip = _navigationCollapsed ? "Développer la navigation" : "Réduire la navigation";
        CollapseNavIcon.Icon = _navigationCollapsed ? "panel-expand" : "panel-collapse";
        AutomationProperties.SetName(
            CollapseNavButton,
            CollapseNavButton.ToolTip?.ToString() ?? "Réduire la navigation");
        CollapseNavButton.HorizontalAlignment = _navigationCollapsed
            ? HorizontalAlignment.Center
            : HorizontalAlignment.Stretch;
        CollapseNavButton.Width = _navigationCollapsed ? 44 : double.NaN;
        ReduceButton.HorizontalContentAlignment = _navigationCollapsed
            ? HorizontalAlignment.Center
            : HorizontalAlignment.Left;
        ReduceButton.Width = _navigationCollapsed ? 44 : double.NaN;
        ReduceButton.Padding = new Thickness(0);

        foreach (var item in _navigation.Values)
        {
            item.Label.Visibility = _navigationCollapsed ? Visibility.Collapsed : Visibility.Visible;
            item.Icon.Width = 20;
            item.Icon.Height = 20;
            item.Icon.Margin = _navigationCollapsed ? new Thickness(0) : new Thickness(0, 0, 10, 0);
            item.Button.HorizontalContentAlignment = _navigationCollapsed
                ? HorizontalAlignment.Center
                : HorizontalAlignment.Left;
            item.Button.Width = _navigationCollapsed ? 44 : double.NaN;
            item.Button.Padding = new Thickness(0);
        }
    }

    private void ConfigureNavigation()
    {
        AddNavigationItem(NavDashboard, "dashboard", "Tableau de bord");
        AddNavigationItem(NavAgenda, "calendar", "Agenda");
        AddNavigationItem(NavDocuments, "document", "Documents");
        AddNavigationItem(NavExplorer, "open-folder", "Explorateur");
        AddNavigationItem(NavGrades, "grades", "Relevé de notes");
        AddNavigationItem(NavNotes, "notes", "Notes rapides");
        AddNavigationItem(NavSettings, "settings", "Paramètres");
        ApplyNavigationLayout();
    }

    private void AddNavigationItem(Button button, string iconName, string label, SvgIcon? icon = null, TextBlock? text = null)
    {
        icon ??= new SvgIcon
        {
            Icon = iconName,
            Width = 22,
            Height = 22,
            Stroke = (Brush)FindResource("MutedBrush"),
            Margin = new Thickness(0, 0, 12, 0)
        };
        text ??= new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(icon);
        content.Children.Add(text);
        button.Content = content;
        button.ToolTip = label;
        button.HorizontalContentAlignment = HorizontalAlignment.Left;
        _navigation.Add(label, (button, text, icon));
    }

    public async Task OpenDocumentInEditorAsync(string path)
    {
        var editor = GetEditorPage();
        if (!await editor.OpenDocumentAsync(path)) return;
        PageHost.Content = editor;
        _currentPage = "editor";
        SetNavigationSelection(_currentPage);
    }

    public async Task OpenCourseForSubjectAsync(string subject)
    {
        if (_currentPage == "editor" &&
            _pages.TryGetValue("editor", out var current) &&
            current is EditorWindow currentEditor &&
            !await currentEditor.PrepareToLeaveAsync())
            return;

        var editor = GetEditorPage();
        var coursePath = new DocumentService().GetLatestCourseDocument(subject);
        var opened = coursePath is not null
            ? await editor.OpenDocumentAsync(coursePath)
            : await editor.StartNewDocumentForSubjectAsync(subject);
        if (!opened) return;

        PageHost.Content = editor;
        _currentPage = "editor";
        SetNavigationSelection(_currentPage);
    }

    public async Task<bool> PrepareDocumentForDeletionAsync(string path)
    {
        if (_pages.TryGetValue("editor", out var page) && page is EditorWindow editor)
            return await editor.PrepareDocumentDeletionAsync(path);
        return true;
    }

    private async Task NavigateToPageAsync(string page)
    {
        if (_currentPage == page) return;
        if (_currentPage == "editor" && _pages.TryGetValue("editor", out var current) &&
            current is EditorWindow editor && !await editor.PrepareToLeaveAsync())
            return;
        if (_currentPage == "notes" && _pages.TryGetValue("notes", out var notesPage) &&
            notesPage is QuickNotesWindow notes)
            notes.PrepareToLeave();

        if (page == "settings") _previousPage = _currentPage;
        if (page == "dashboard")
        {
            PageHost.Content = _dashboardPage;
        }
        else
        {
            PageHost.Content = page switch
            {
                "agenda" => GetPage("agenda", () => new AgendaWindow()),
                "editor" => GetPage("editor", () => new EditorWindow()),
                "explorer" => GetPage("explorer", () => new DocumentExplorerWindow()),
                "notes" => GetPage("notes", () => new QuickNotesWindow()),
                "grades" => GetPage("grades", () => new GradebookWindow()),
                "settings" => GetPage("settings", () => new SettingsWindow()),
                _ => throw new ArgumentOutOfRangeException(nameof(page), page, "Page inconnue.")
            };
        }
        _currentPage = page;
        SetNavigationSelection(page);
        if (page == "agenda" && _pages.TryGetValue("agenda", out var agendaPage) && agendaPage is AgendaWindow agenda)
        {
            agenda.ReloadSubjects();
            RefreshTaskCounters();
        }
        if (page == "dashboard")
            RefreshDashboardData();
    }

    private T GetPage<T>(string key, Func<T> create) where T : UserControl
    {
        if (_pages.TryGetValue(key, out var existing)) return (T)existing;
        var page = create();
        _pages.Add(key, page);
        return page;
    }

    private EditorWindow GetEditorPage() => GetPage("editor", () => new EditorWindow());

    public void RefreshAgendaCounters() => RefreshTaskCounters();

    public void RefreshSchedule()
    {
        _scheduleRepository = new ScheduleRepository();
        _scheduler = new SchedulerService(_scheduleRepository, new WeekResolver());
        RefreshDashboard();
        RefreshDashboardData();
    }

    public void RefreshDashboardData()
    {
        try
        {
            var agenda = new AgendaService().Load()
                .Where(item => !item.IsDone)
                .OrderBy(item => item.DueDate.Date)
                .ThenBy(item => item.DueTime ?? TimeOnly.MinValue)
                .Take(3)
                .ToList();
            UpcomingTasksText.Text = agenda.Count == 0
                ? "Aucune échéance enregistrée."
                : string.Join(Environment.NewLine, agenda.Select(item =>
                    $"• {item.DueDate.ToString("ddd d MMM", FrenchCulture)} · {item.Title}" +
                    (string.IsNullOrWhiteSpace(item.Subject) ? "" : $" · {item.Subject}")));

            var grades = new GradeService().Load();
            var average = GradeService.CalculateAverage(grades);
            GradeSummaryText.Text = average is null
                ? "Aucune note enregistrée."
                : $"{average.Value.ToString("0.00", FrenchCulture)}/20 de moyenne pondérée · {grades.Count} évaluation(s)";

            var subjects = new SubjectService().Load()
                .Concat(new DocumentService().GetSubjectsWithDocuments())
                .Concat(grades.Select(grade => grade.Subject))
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(subject => subject, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            SubjectShortcuts.Children.Clear();
            if (subjects.Count == 0)
            {
                SubjectShortcuts.Children.Add(new TextBlock
                {
                    Text = "Aucune matière configurée. Ajoute-en dans les paramètres ou dans ton emploi du temps.",
                    Foreground = (Brush)FindResource("MutedBrush"),
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            foreach (var subject in subjects)
            {
                var button = new Button
                {
                    Tag = subject,
                    Margin = new Thickness(0, 0, 8, 8),
                    ToolTip = $"Ouvrir le dernier cours enregistré en {subject}"
                };
                AutomationProperties.SetName(button, $"Ouvrir le cours de {subject}");
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                content.Children.Add(new SvgIcon
                {
                    Icon = "document",
                    Width = 16,
                    Height = 16,
                    Stroke = (Brush)FindResource("AccentBrush"),
                    Margin = new Thickness(0, 0, 7, 0)
                });
                content.Children.Add(new TextBlock { Text = subject, VerticalAlignment = VerticalAlignment.Center });
                button.Content = content;
                button.Click += SubjectCourse_Click;
                SubjectShortcuts.Children.Add(button);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            UpcomingTasksText.Text = "Lecture des données scolaires impossible.";
            GradeSummaryText.Text = ex.Message;
            SubjectShortcuts.Children.Clear();
            SubjectShortcuts.Children.Add(new TextBlock
            {
                Text = "Vérifie les données locales avant de réessayer.",
                Foreground = (Brush)FindResource("MutedBrush")
            });
        }
    }

    private async void SubjectCourse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string subject })
            await OpenCourseForSubjectAsync(subject);
    }

    private void SetNavigationSelection(string page)
    {
        BrandIcon.Icon = page == "editor" ? "document" : "app-mark";
        var selectedBackground = (Brush)FindResource("AccentSubtleBrush");
        var selectedForeground = (Brush)FindResource("AccentBrush");
        var inactiveForeground = (Brush)FindResource("MutedBrush");
        var navigation = new (string Page, Button Button)[]
        {
            ("dashboard", NavDashboard),
            ("agenda", NavAgenda),
            ("editor", NavDocuments),
            ("explorer", NavExplorer),
            ("grades", NavGrades),
            ("notes", NavNotes),
            ("settings", NavSettings)
        };

        foreach (var item in navigation)
        {
            var isSelected = item.Page == page;
            item.Button.Background = isSelected ? selectedBackground : Brushes.Transparent;
            item.Button.Foreground = isSelected ? selectedForeground : inactiveForeground;
            if (item.Button.Content is StackPanel { Children.Count: > 0 } content &&
                content.Children[0] is SvgIcon icon)
                icon.Stroke = isSelected ? selectedForeground : inactiveForeground;
        }
    }

    private void ReduceButton_Click(object sender, RoutedEventArgs e) => AskToMinimize();

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private async void CloseWindow_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage == "editor" && _pages.TryGetValue("editor", out var editorPage) &&
            editorPage is EditorWindow editor && !await editor.PrepareToLeaveAsync())
            return;
        if (_currentPage == "notes" && _pages.TryGetValue("notes", out var notesPage) &&
            notesPage is QuickNotesWindow notes)
            notes.PrepareToLeave();
        Close();
    }

    private void HeaderDrag_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is Button) return;
        if (e.ClickCount == 2)
        {
            MaximizeWindow_Click(sender, e);
            return;
        }
        if (WindowState == WindowState.Normal)
            DragMove();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        AskToMinimize();
    }

    private void AskToMinimize()
    {
        var answer = MessageBox.Show(
            "Voulez-vous réduire SchoolDesk dans la barre des tâches ?",
            "Réduire SchoolDesk", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Yes)
            WindowState = WindowState.Minimized;
    }
}
