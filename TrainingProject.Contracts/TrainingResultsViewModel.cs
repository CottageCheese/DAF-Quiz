namespace TrainingProject.Contracts;

public class TrainingResultsViewModel
{
    public int TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public int PassingScorePercent { get; set; }
    public int TotalAttempts { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public int UniqueUserCount { get; set; }
    public int UniquePassedUserCount { get; set; }
    public List<TrainingUserResult> Users { get; set; } = new();
}

public class TrainingUserResult
{
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public int BestScore { get; set; }
    public int TotalQuestions { get; set; }
    public double BestPercentage { get; set; }
    public bool HasPassed { get; set; }
    public DateTime LastAttemptAt { get; set; }
    public DateTime? FirstPassedAt { get; set; }
}
