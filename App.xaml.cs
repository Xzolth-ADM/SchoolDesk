using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using SchoolDesk.Models;
using SchoolDesk.Services;

namespace SchoolDesk;

public partial class App : Application
{
    private string ErrorLogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SchoolDesk", "errors.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        var appearance = new AppearancePreferences();
        try
        {
            appearance = new AppearanceService().Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            LogException("Préférences d’apparence", ex);
            MessageBox.Show(
                $"Les préférences d’apparence sont illisibles. SchoolDesk démarre avec le thème par défaut.\n\n{ex.Message}",
                "Préférences réinitialisées",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        AppearanceService.Apply(appearance);
        try
        {
            if (!EnsureDocumentStorage())
            {
                Shutdown();
                return;
            }

            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            LogException("Démarrage", ex);
            MessageBox.Show(
                $"SchoolDesk n'a pas pu démarrer. Les détails sont enregistrés dans :\n{ErrorLogPath}\n\n{ex.Message}",
                "Erreur de démarrage",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private static bool EnsureDocumentStorage()
    {
        var documents = new DocumentService();
        if (documents.IsConfigured)
            return true;

        var legacyFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "SchoolDesk");
        var dialog = new OpenFolderDialog
        {
            Title = "Choisis où enregistrer tes documents SchoolDesk",
            InitialDirectory = Directory.Exists(legacyFolder)
                ? legacyFolder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Multiselect = false
        };
        if (dialog.ShowDialog() != true)
        {
            MessageBox.Show(
                "Aucun dossier n’a été choisi. SchoolDesk se ferme sans définir d’emplacement par défaut. Relance l’application pour choisir où enregistrer tes documents.",
                "Dossier des documents requis",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return false;
        }

        documents.ConfigureRoot(dialog.FolderName);
        return true;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogException("Interface", e.Exception);
        MessageBox.Show(
            $"Une erreur inattendue s'est produite. Les détails ont été enregistrés dans :\n{ErrorLogPath}\n\n{e.Exception.Message}",
            "Erreur SchoolDesk",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogException("Tâche en arrière-plan", e.Exception);
        e.SetObserved();
    }

    private void LogException(string source, Exception exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ErrorLogPath)!);
            File.AppendAllText(ErrorLogPath, $"[{DateTime.Now:O}] {source}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception logException) when (logException is IOException or UnauthorizedAccessException)
        {
        }
    }
}
