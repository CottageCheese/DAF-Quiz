using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingProject.Contracts;
using TrainingProject.Web.Models.ViewModels;
using TrainingProject.Web.Services;

namespace TrainingProject.Web.Controllers;

[Authorize]
public class DashboardController(IPublicApiClient apiClient) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var trainingsTask = apiClient.GetTrainingsAsync();
        var historyTask = apiClient.GetMyHistoryAsync();
        await Task.WhenAll(trainingsTask, historyTask);

        var trainings = trainingsTask.Result;
        var history = historyTask.Result;

        var model = new DashboardPageViewModel
        {
            DisplayName = User.Identity?.Name ?? "there",
            PendingTrainings = trainings
                .Where(q => q.Mode == TrainingMode.Competitive && !q.UserHasCompleted)
                .ToList(),
            OpenSurveys = trainings
                .Where(q => q.Mode == TrainingMode.Survey && !q.UserHasCompleted)
                .ToList(),
            TrainingTodo = trainings
                .Where(q => q.Mode == TrainingMode.Training && !q.UserHasPassed)
                .ToList(),
            RecentAttempts = history.Take(5).ToList(),
            TrainingsTaken = history.Count(h => h.Mode == TrainingMode.Competitive),
            TrainingPassed = trainings.Count(q => q.Mode == TrainingMode.Training && q.UserHasPassed),
            SurveysSubmitted = history.Count(h => h.Mode == TrainingMode.Survey)
        };

        return View(model);
    }
}
