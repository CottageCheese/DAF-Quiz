using QuizProject.Contracts;
using QuizProject.Web.Common.Services;

namespace QuizProject.Web.Admin.Services;

/// <summary>API client for the admin site.</summary>
public interface IAdminApiClient : IAuthApiClient
{
    Task<PagedResult<AdminQuizListViewModel>> GetAdminQuizzesAsync(int page = 1, int pageSize = 20);
    Task<AdminQuizDetailViewModel?> GetAdminQuizAsync(int id);
    Task<AdminQuizDetailViewModel?> CreateQuizAsync(CreateQuizRequest request);
    Task<AdminQuizDetailViewModel?> UpdateQuizAsync(int id, UpdateQuizRequest request);
    Task<bool> DeleteQuizAsync(int id);

    Task<AdminQuestionViewModel?> AddQuestionAsync(int quizId, string text, int displayOrder,
        List<(string Text, bool IsCorrect)> answers);

    Task<AdminQuestionViewModel?> UpdateQuestionAsync(int quizId, int questionId, string text, int displayOrder,
        List<(string Text, bool IsCorrect)> answers);

    Task<bool> DeleteQuestionAsync(int quizId, int questionId);

    Task<SurveyResultsViewModel?> GetSurveyResultsAsync(int quizId);
    Task<TrainingResultsViewModel?> GetTrainingResultsAsync(int quizId);

    Task<List<TrainingAuditLogViewModel>> GetTrainingAuditLogAsync(int take = 200);
}
