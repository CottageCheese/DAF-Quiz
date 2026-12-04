using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrainingProject.Contracts;
using TrainingProject.Web.Services;

namespace TrainingProject.Web.Controllers;

[Authorize]
public class TrainingController(IPublicApiClient apiClient) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var trainings = await apiClient.GetTrainingsAsync();
        return View(trainings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int trainingId)
    {
        var model = await apiClient.StartAttemptAsync(trainingId);
        if (model is null)
        {
            TempData["Error"] = "Training not found or is no longer active.";
            return RedirectToAction(nameof(Index));
        }

        return View("Take", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(SubmitTrainingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please answer all questions before submitting.";
            return RedirectToAction(nameof(Index));
        }

        var result = await apiClient.SubmitAttemptAsync(model.AttemptId, model.Selections);
        if (result is null)
        {
            TempData["Error"] = "Unable to submit training. It may have already been completed.";
            return RedirectToAction(nameof(Index));
        }

        return View("Results", result);
    }

    [HttpGet]
    public async Task<IActionResult> Results(int attemptId)
    {
        var result = await apiClient.GetResultAsync(attemptId);
        if (result is null) return NotFound();

        return View(result);
    }
}
