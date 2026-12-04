namespace TrainingProject.Domain.Models.Domain;

public class TrainingAuditLog
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public int TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public double Percentage { get; set; }
    public bool Passed { get; set; }
    public DateTime CompletedAt { get; set; }
    public DateTime RecordedAt { get; set; }
}
