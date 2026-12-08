using System.IO;
using System.Text.Json;
using SchoolDesk.Models;

namespace SchoolDesk.Services;

public sealed class GradeService(string? filePath = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath = filePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SchoolDesk",
        "grades.json");

    public List<GradeEntry> Load()
    {
        if (!File.Exists(_filePath))
            return [];

        try
        {
            var grades = JsonSerializer.Deserialize<List<GradeEntry>>(File.ReadAllText(_filePath))
                ?? throw new JsonException("Le relevé de notes est vide.");
            if (grades.Any(grade => grade is null ||
                string.IsNullOrWhiteSpace(grade.Subject) ||
                string.IsNullOrWhiteSpace(grade.Title) ||
                !double.IsFinite(grade.Score) ||
                !double.IsFinite(grade.MaximumScore) ||
                !double.IsFinite(grade.Coefficient) ||
                grade.Score < 0 ||
                grade.MaximumScore <= 0 ||
                grade.Score > grade.MaximumScore ||
                grade.Coefficient <= 0))
                throw new JsonException("Le relevé contient une note invalide.");

            return grades;
        }
        catch (JsonException ex)
        {
            var backupPath = _filePath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(_filePath, backupPath, false);
            throw new InvalidDataException(
                $"Le relevé de notes est illisible. Une copie a été conservée ici : {backupPath}",
                ex);
        }
    }

    public void Save(IEnumerable<GradeEntry> grades)
    {
        var normalized = grades.ToList();
        if (normalized.Any(grade =>
            string.IsNullOrWhiteSpace(grade.Subject) ||
            string.IsNullOrWhiteSpace(grade.Title) ||
            !double.IsFinite(grade.Score) ||
            !double.IsFinite(grade.MaximumScore) ||
            !double.IsFinite(grade.Coefficient) ||
            grade.Score < 0 ||
            grade.MaximumScore <= 0 ||
            grade.Score > grade.MaximumScore ||
            grade.Coefficient <= 0))
            throw new InvalidDataException("Vérifie la matière, l'intitulé, la note, le barème et le coefficient.");

        var directory = Path.GetDirectoryName(Path.GetFullPath(_filePath))!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _filePath + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(normalized, JsonOptions));
            if (File.Exists(_filePath) && !File.Exists(_filePath + ".bak"))
                File.Copy(_filePath, _filePath + ".bak");
            File.Move(temporaryPath, _filePath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public static double? CalculateAverage(IEnumerable<GradeEntry> grades)
    {
        var values = grades.ToList();
        var totalCoefficient = values.Sum(grade => grade.Coefficient);
        return totalCoefficient == 0
            ? null
            : values.Sum(grade => grade.ScoreOutOfTwenty * grade.Coefficient) / totalCoefficient;
    }
}
