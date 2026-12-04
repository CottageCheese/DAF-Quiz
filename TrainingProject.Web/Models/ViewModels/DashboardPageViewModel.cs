using TrainingProject.Contracts;

namespace TrainingProject.Web.Models.ViewModels;

public class DashboardPageViewModel
{
    public string DisplayName { get; set; } = string.Empty;

    public List<TrainingListViewModel> PendingTrainings { get; set; } = new();
    public List<TrainingListViewModel> OpenSurveys { get; set; } = new();
    public List<TrainingListViewModel> TrainingTodo { get; set; } = new();
    public List<UserAttemptHistoryViewModel> RecentAttempts { get; set; } = new();

    public int TrainingsTaken { get; set; }
    public int TrainingPassed { get; set; }
    public int SurveysSubmitted { get; set; }
}
