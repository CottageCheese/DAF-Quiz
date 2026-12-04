using QuizProject.Contracts;

namespace QuizProject.Web.Models.ViewModels;

public class DashboardPageViewModel
{
    public string DisplayName { get; set; } = string.Empty;

    public List<QuizListViewModel> PendingQuizzes { get; set; } = new();
    public List<QuizListViewModel> OpenSurveys { get; set; } = new();
    public List<QuizListViewModel> TrainingTodo { get; set; } = new();
    public List<UserAttemptHistoryViewModel> RecentAttempts { get; set; } = new();

    public int QuizzesTaken { get; set; }
    public int TrainingPassed { get; set; }
    public int SurveysSubmitted { get; set; }
}
