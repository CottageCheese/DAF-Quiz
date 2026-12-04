using TrainingProject.Contracts;
using TrainingProject.Web.Models.ViewModels;
using TrainingProject.Web.Common.Services;

namespace TrainingProject.Web.Services;

/// <summary>API client for the public training-taking site.</summary>
public interface IPublicApiClient : IAuthApiClient
{
    // Trainings
    Task<List<TrainingListViewModel>> GetTrainingsAsync();
    Task<TakeTrainingViewModel?> StartAttemptAsync(int trainingId);
    Task<TrainingResultViewModel?> SubmitAttemptAsync(int attemptId, List<QuestionAnswerSelection> selections);
    Task<TrainingResultViewModel?> GetResultAsync(int attemptId);

    // History
    Task<List<UserAttemptHistoryViewModel>> GetMyHistoryAsync();
}
