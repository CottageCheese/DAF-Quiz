using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizProject.Contracts;
using QuizProject.Web.Models.ViewModels;
using QuizProject.Web.Services;

namespace QuizProject.Web.Controllers;

[Authorize]
public class DashboardController(IPublicApiClient apiClient) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var quizzesTask = apiClient.GetQuizzesAsync();
        var historyTask = apiClient.GetMyHistoryAsync();
        await Task.WhenAll(quizzesTask, historyTask);

        var quizzes = quizzesTask.Result;
        var history = historyTask.Result;

        var model = new DashboardPageViewModel
        {
            DisplayName = User.Identity?.Name ?? "there",
            PendingQuizzes = quizzes
                .Where(q => q.Mode == QuizMode.Competitive && !q.UserHasCompleted)
                .ToList(),
            OpenSurveys = quizzes
                .Where(q => q.Mode == QuizMode.Survey && !q.UserHasCompleted)
                .ToList(),
            TrainingTodo = quizzes
                .Where(q => q.Mode == QuizMode.Training && !q.UserHasPassed)
                .ToList(),
            RecentAttempts = history.Take(5).ToList(),
            QuizzesTaken = history.Count(h => h.Mode == QuizMode.Competitive),
            TrainingPassed = quizzes.Count(q => q.Mode == QuizMode.Training && q.UserHasPassed),
            SurveysSubmitted = history.Count(h => h.Mode == QuizMode.Survey)
        };

        return View(model);
    }
}
