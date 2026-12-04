namespace QuizProject.Contracts;

public class TrainingAuditLogViewModel
{
    public int AttemptId { get; set; }
    public int QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public double Percentage { get; set; }
    public bool Passed { get; set; }
    public DateTime CompletedAt { get; set; }
    public DateTime RecordedAt { get; set; }
}
