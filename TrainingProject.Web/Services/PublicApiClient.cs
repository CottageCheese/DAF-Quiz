using TrainingProject.Contracts;
using TrainingProject.Web.Common.Services;
using TrainingProject.Web.Models.ViewModels;

namespace TrainingProject.Web.Services;

public class PublicApiClient(
    HttpClient http,
    ITokenStorageService tokenStorage) : ApiClientBase(http, tokenStorage), IPublicApiClient
{
    // Trainings

    public async Task<List<TrainingListViewModel>> GetTrainingsAsync()
    {
        var response = await SendWithAuthAsync(HttpMethod.Get, "api/trainings");
        if (response is null || !response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<List<TrainingListViewModel>>(JsonOpts) ?? [];
    }

    public async Task<TakeTrainingViewModel?> StartAttemptAsync(int trainingId)
    {
        var response = await SendWithAuthAsync(HttpMethod.Post, $"api/trainings/{trainingId}/start");
        if (response is null || !response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<TakeTrainingViewModel>(JsonOpts);
    }

    public async Task<TrainingResultViewModel?> SubmitAttemptAsync(int attemptId, List<QuestionAnswerSelection> selections)
    {
        var response = await SendWithAuthAsync(HttpMethod.Post,
            $"api/trainings/attempts/{attemptId}/submit", selections);
        if (response is null || !response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<TrainingResultViewModel>(JsonOpts);
    }

    public async Task<TrainingResultViewModel?> GetResultAsync(int attemptId)
    {
        var response = await SendWithAuthAsync(HttpMethod.Get,
            $"api/trainings/attempts/{attemptId}/result");
        if (response is null || !response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<TrainingResultViewModel>(JsonOpts);
    }

    // History

    public async Task<List<UserAttemptHistoryViewModel>> GetMyHistoryAsync()
    {
        var response = await SendWithAuthAsync(HttpMethod.Get, "api/trainings/my-history");
        if (response is null || !response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<List<UserAttemptHistoryViewModel>>(JsonOpts) ?? [];
    }

}
