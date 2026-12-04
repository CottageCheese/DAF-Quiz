namespace TrainingProject.Contracts;

public class SurveyResultsViewModel
{
    public int TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public int ResponseCount { get; set; }
    public bool AnonymousResults { get; set; }
    public List<SurveyQuestionResult> Questions { get; set; } = new();
}

public class SurveyQuestionResult
{
    public int QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public int TotalResponses { get; set; }
    public List<SurveyAnswerResult> Answers { get; set; } = new();
}

public class SurveyAnswerResult
{
    public int AnswerId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}
