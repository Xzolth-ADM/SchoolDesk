using System.Text.Json.Serialization;

namespace SchoolDesk.Models;

public sealed class GradeEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public double Score { get; set; }
    public double MaximumScore { get; set; } = 20;
    public double Coefficient { get; set; } = 1;
    public DateTime Date { get; set; } = DateTime.Today;
    public string Comment { get; set; } = string.Empty;
    [JsonIgnore]
    public double ScoreOutOfTwenty => MaximumScore <= 0 ? 0 : Score / MaximumScore * 20;
}
