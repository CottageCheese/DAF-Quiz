using QuizProject.Contracts;

namespace QuizProject.Domain.Services;

public interface IQuizService
{
    Task<List<QuizListViewModel>> GetActiveQuizzesAsync(CancellationToken ct = default);

    Task<List<QuizListViewModel>> GetActiveQuizzesForUserAsync(string userId, CancellationToken ct = default);
    Task<TakeQuizViewModel?> StartAttemptAsync(int quizId, string userId, CancellationToken ct = default);

    Task<QuizResultViewModel?> SubmitAttemptAsync(SubmitQuizViewModel submission, string userId,
        CancellationToken ct = default);

    Task<QuizResultViewModel?> GetResultAsync(int attemptId, string userId, CancellationToken ct = default);
    Task<List<UserAttemptHistoryViewModel>> GetUserAttemptHistoryAsync(string userId, CancellationToken ct = default);
}