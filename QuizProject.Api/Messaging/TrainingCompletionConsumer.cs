using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using QuizProject.Contracts;
using QuizProject.Domain.Data;
using QuizProject.Domain.Models.Domain;

namespace QuizProject.Api.Messaging;

public sealed class TrainingCompletionConsumer : BackgroundService
{
    private const int DefaultPassingScorePercent = 70;

    private readonly ILogger<TrainingCompletionConsumer> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ServiceBusProcessor _processor;

    public TrainingCompletionConsumer(
        ServiceBusClient client,
        IServiceScopeFactory scopeFactory,
        ILogger<TrainingCompletionConsumer> logger)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _processor = client.CreateProcessor(
            "quiz-events",
            "quiz-result-notification",
            new ServiceBusProcessorOptions { MaxConcurrentCalls = 2 });

        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _processor.StartProcessingAsync(stoppingToken);
        await Task.Delay(Timeout.Infinite, stoppingToken).ContinueWith(_ => { });
        await _processor.StopProcessingAsync();
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        var evt = JsonSerializer.Deserialize<QuizAttemptCompletedEvent>(args.Message.Body)!;

        var pct = evt.TotalQuestions > 0 ? (double)evt.Score / evt.TotalQuestions * 100 : 0;

        _logger.LogInformation(
            "RESULT NOTIFICATION [stub] — '{User}' completed '{Quiz}': {Score}/{Total} ({Pct:F1}%)",
            evt.UserDisplayName, evt.QuizTitle, evt.Score, evt.TotalQuestions, pct);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var passingThreshold = await db.Quizzes
                .Where(q => q.Id == evt.QuizId)
                .Select(q => q.PassingScorePercent)
                .FirstOrDefaultAsync(args.CancellationToken)
                ?? DefaultPassingScorePercent;

            var audit = new TrainingAuditLog
            {
                AttemptId = evt.AttemptId,
                QuizId = evt.QuizId,
                QuizTitle = evt.QuizTitle,
                UserId = evt.UserId,
                UserDisplayName = evt.UserDisplayName,
                Score = evt.Score,
                TotalQuestions = evt.TotalQuestions,
                Percentage = pct,
                Passed = pct >= passingThreshold,
                CompletedAt = evt.CompletedAt,
                RecordedAt = DateTime.UtcNow
            };

            db.TrainingAuditLogs.Add(audit);
            await db.SaveChangesAsync(args.CancellationToken);

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to write TrainingAuditLog for attempt {AttemptId}; abandoning message",
                evt.AttemptId);
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception,
            "Error in {Processor}: {ErrorSource}", nameof(TrainingCompletionConsumer), args.ErrorSource);
        return Task.CompletedTask;
    }
}
