using System.IO;
using System.Text.Json;

namespace SchoolDesk.Services;

public sealed class DocumentService
{
    public const string NativeExtension = ".sdesk";
    private static readonly JsonSerializerOptions SettingsJsonOptions = new() { WriteIndented = true };
    private readonly string _settingsPath;

    public DocumentService(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SchoolDesk",
            "documents-location.json");
    }

    public bool IsConfigured => LoadRoot() is not null;

    public string Root => LoadRoot()
        ?? throw new InvalidOperationException("Choisis un dossier pour les documents SchoolDesk.");

    public void ConfigureRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException("Choisis un chemin de dossier absolu.", nameof(path));

        var root = Path.GetFullPath(path);
        Directory.CreateDirectory(root);
        var settings = Path.GetDirectoryName(Path.GetFullPath(_settingsPath))
            ?? throw new IOException("Le dossier des préférences SchoolDesk est introuvable.");
        Directory.CreateDirectory(settings);

        var temporaryPath = _settingsPath + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(new RootSettings(root), SettingsJsonOptions));
            File.Move(temporaryPath, _settingsPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public string SubjectFolder(string subject, string type)
    {
        var path = Path.Combine(Root, Clean(subject), Clean(type));
        Directory.CreateDirectory(path);
        return path;
    }

    public string GetSubjectFolder(string subject, string type) =>
        Path.Combine(Root, Clean(subject), Clean(type));

    public bool HasSubjectContent(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
            return false;

        var subjectFolder = Path.Combine(Root, Clean(subject));
        if (!Directory.Exists(subjectFolder))
            return false;

        return Directory.EnumerateFileSystemEntries(subjectFolder, "*", SearchOption.AllDirectories).Any();
    }

    public string? GetLatestCourseDocument(string subject)
    {
        var folder = GetSubjectFolder(subject, "Cours");
        if (!Directory.Exists(folder))
            return null;

        return EnumerateDocuments(folder)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenBy(file => file.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(file => file.FullName)
            .FirstOrDefault();
    }

    public List<string> GetSubjectsWithDocuments()
    {
        if (!Directory.Exists(Root))
            return [];

        return Directory.GetDirectories(Root)
            .Where(directory => EnumerateDocuments(directory, SearchOption.AllDirectories).Any())
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public IEnumerable<string> EnumerateDocuments(
        string folder,
        SearchOption searchOption = SearchOption.TopDirectoryOnly) =>
        Directory.EnumerateFiles(folder, "*", searchOption)
            .Where(IsSupportedDocumentPath);

    public bool IsSupportedDocumentPath(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(NativeExtension, StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".docx", StringComparison.OrdinalIgnoreCase);
    }

    private string? LoadRoot()
    {
        if (!File.Exists(_settingsPath))
            return null;

        var settings = JsonSerializer.Deserialize<RootSettings>(File.ReadAllText(_settingsPath))
            ?? throw new InvalidDataException("Le dossier des documents SchoolDesk est illisible.");
        if (string.IsNullOrWhiteSpace(settings.Root) || !Path.IsPathFullyQualified(settings.Root))
            throw new InvalidDataException("Le chemin des documents SchoolDesk est invalide.");
        return Path.GetFullPath(settings.Root);
    }

    private sealed record RootSettings(string Root);

    private static string Clean(string? value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string((value ?? string.Empty).Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) || cleaned is "." or ".." ? "Sans matière" : cleaned;
    }
}
