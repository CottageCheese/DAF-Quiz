using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using QuizProject.Contracts;
using QuizProject.Domain.Data;
using QuizProject.Domain.Exceptions;
using QuizProject.Domain.Extensions;
using QuizProject.Domain.Models.Domain;

namespace QuizProject.Domain.Services;

public class QuizService(
    ApplicationDbContext db,
    IDistributedCache cache,
    ILogger<QuizService> logger,
    IQuizEventPublisher publisher) : IQuizService
{
    public const string ActiveQuizzesCacheKey = "quizzes:active";

    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    public async Task<List<QuizListViewModel>> GetActiveQuizzesAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetAsync<List<QuizListViewModel>>(ActiveQuizzesCacheKey, ct);
        if (cached is not null) return cached;

        logger.LogInformation("Cache miss for active quizzes — querying database");
        var now = DateTime.UtcNow;
        var result = await db.Quizzes
            .AsNoTracking()
            .Where(q => q.PublishedAt != null && q.PublishedAt <= now)
            .Select(q => new QuizListViewModel
            {
                Id = q.Id,
                Title = q.Title,
                Description = q.Description,
                QuestionCount = q.Questions.Count(),
                AttemptCount = q.Attempts.Count(a => a.CompletedAt != null),
                CreatedAt = q.CreatedAt,
                Mode = q.Mode
            })
            .OrderBy(q => q.Title)
            .ToListAsync(ct);

        await cache.SetAsync(ActiveQuizzesCacheKey, result, CacheOptions, ct);
        return result;
    }

    public async Task<List<QuizListViewModel>> GetActiveQuizzesForUserAsync(string userId,
        CancellationToken ct = default)
    {
        var cached = await GetActiveQuizzesAsync(ct);
        // Clone so per-user flags don't leak into the shared cache entry.
        var quizzes = cached.Select(q => new QuizListViewModel
        {
            Id = q.Id,
            Title = q.Title,
            Description = q.Description,
            QuestionCount = q.QuestionCount,
            AttemptCount = q.AttemptCount,
            CreatedAt = q.CreatedAt,
            Mode = q.Mode
        }).ToList();

        if (quizzes.Count == 0) return quizzes;

        var quizIds = quizzes.Select(q => q.Id).ToList();

        var attempts = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt != null && quizIds.Contains(a.QuizId))
            .Select(a => new
            {
                a.Id,
                a.QuizId,
                a.Score,
                a.TotalQuestions
            })
            .ToListAsync(ct);

        if (attempts.Count == 0) return quizzes;

        var passingByQuiz = await db.Quizzes
            .AsNoTracking()
            .Where(q => quizIds.Contains(q.Id))
            .Select(q => new { q.Id, q.PassingScorePercent })
            .ToDictionaryAsync(q => q.Id, q => q.PassingScorePercent ?? 0, ct);

        var byQuiz = attempts.GroupBy(a => a.QuizId).ToDictionary(g => g.Key, g => g.ToList());

        foreach (var quiz in quizzes)
        {
            if (!byQuiz.TryGetValue(quiz.Id, out var userAttempts)) continue;

            quiz.UserHasCompleted = true;
            var best = userAttempts
                .OrderByDescending(a => a.TotalQuestions == 0 ? 0 : a.Score * 100.0 / a.TotalQuestions)
                .First();
            quiz.UserBestAttemptId = best.Id;

            var threshold = passingByQuiz.GetValueOrDefault(quiz.Id);
            var bestPct = best.TotalQuestions == 0 ? 0 : best.Score * 100.0 / best.TotalQuestions;
            quiz.UserHasPassed = bestPct >= threshold;
        }

        return quizzes;
    }

    public async Task<TakeQuizViewModel?> StartAttemptAsync(int quizId, string userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var quiz = await db.Quizzes
            .AsNoTracking()
            .Where(q => q.Id == quizId && q.PublishedAt != null && q.PublishedAt <= now)
            .Include(q => q.Questions.OrderBy(qu => qu.DisplayOrder))
            .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(ct);

        if (quiz is null) return null;

        var completedAttempts = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.QuizId == quizId && a.UserId == userId && a.CompletedAt != null)
            .Select(a => new { a.Score, a.TotalQuestions })
            .ToListAsync(ct);

        if (completedAttempts.Count > 0)
        {
            switch (quiz.Mode)
            {
                case QuizMode.Competitive:
                    throw new DomainValidationException(
                        "You have already completed this quiz. Only one attempt is allowed.");
                case QuizMode.Survey:
                    throw new DomainValidationException(
                        "You have already submitted a response to this survey.");
                case QuizMode.Training:
                    var threshold = quiz.PassingScorePercent ?? 0;
                    var alreadyPassed = completedAttempts.Any(a =>
                        a.TotalQuestions > 0 && a.Score * 100.0 / a.TotalQuestions >= threshold);
                    if (alreadyPassed)
                        throw new DomainValidationException(
                            "You have already passed this training. No further attempts are needed.");
                    break;
            }
        }

        var attempt = new QuizAttempt
        {
            UserId = userId,
            QuizId = quizId,
            StartedAt = DateTime.UtcNow,
            TotalQuestions = quiz.Questions.Count
        };

        db.Add(attempt);
        await db.SaveChangesAsync(ct);

        return new TakeQuizViewModel
        {
            AttemptId = attempt.Id,
            QuizId = quiz.Id,
            QuizTitle = quiz.Title,
            TotalQuestions = quiz.Questions.Count,
            Questions = quiz.Questions
                .OrderBy(q => q.DisplayOrder)
                .Select(q => new QuizQuestionViewModel
                {
                    QuestionId = q.Id,
                    Text = q.Text,
                    DisplayOrder = q.DisplayOrder,
                    Answers = q.Answers
                        .OrderBy(_ => Random.Shared.Next())
                        .Select(a => new QuizAnswerViewModel
                        {
                            AnswerId = a.Id,
                            Text = a.Text
                        })
                        .ToList()
                })
                .ToList()
        };
    }

    public async Task<QuizResultViewModel?> SubmitAttemptAsync(SubmitQuizViewModel submission, string userId,
        CancellationToken ct = default)
    {
        var attempt = await db.QuizAttempts
            .Where(a => a.Id == submission.AttemptId && a.UserId == userId && a.CompletedAt == null)
            .Include(a => a.Quiz)
            .Include(a => a.User)
            .FirstOrDefaultAsync(ct);

        if (attempt is null) return null;

        var questionIds = submission.Selections.Select(s => s.QuestionId).ToList();
        var questionList = await db.Questions
            .AsNoTracking()
            .Where(q => questionIds.Contains(q.Id) && q.QuizId == attempt.QuizId)
            .Include(q => q.Answers)
            .ToListAsync(ct);

        var attemptAnswerList = new List<QuizAttemptAnswer>();
        var score = 0;

        foreach (var selection in submission.Selections)
        {
            var question = questionList.FirstOrDefault(q => q.Id == selection.QuestionId);
            if (question is null) continue;

            var selectedAnswer = question.Answers.FirstOrDefault(a => a.Id == selection.SelectedAnswerId);
            if (selectedAnswer is null) continue;

            var isCorrect = selectedAnswer.IsCorrect;
            if (isCorrect) score++;

            attemptAnswerList.Add(new QuizAttemptAnswer
            {
                AttemptId = attempt.Id,
                QuestionId = selection.QuestionId,
                SelectedAnswerId = selection.SelectedAnswerId,
                IsCorrect = isCorrect
            });
        }

        attempt.Score = score;
        attempt.CompletedAt = DateTime.UtcNow;
        logger.LogDebug("Attempt {AttemptId} submitted: score {Score}/{Total}", attempt.Id, score,
            attempt.TotalQuestions);
        db.AddRange(attemptAnswerList);
        await db.SaveChangesAsync(ct);

        try
        {
            var evt = new QuizAttemptCompletedEvent
            {
                AttemptId = attempt.Id,
                QuizId = attempt.QuizId,
                QuizTitle = attempt.Quiz.Title,
                UserId = attempt.UserId,
                UserDisplayName = attempt.User.DisplayName,
                Score = attempt.Score,
                TotalQuestions = attempt.TotalQuestions,
                CompletedAt = attempt.CompletedAt!.Value
            };
            await publisher.PublishQuizAttemptCompletedAsync(evt, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to publish {Event} for attempt {AttemptId}",
                nameof(QuizAttemptCompletedEvent), attempt.Id);
        }

        return await BuildResultViewModelAsync(attempt.Id, ct);
    }

    public async Task<QuizResultViewModel?> GetResultAsync(int attemptId, string userId, CancellationToken ct = default)
    {
        var exists = await db.QuizAttempts
            .AnyAsync(a => a.Id == attemptId && a.UserId == userId && a.CompletedAt != null, ct);

        if (!exists) return null;

        return await BuildResultViewModelAsync(attemptId, ct);
    }

    public async Task<List<UserAttemptHistoryViewModel>> GetUserAttemptHistoryAsync(string userId,
        CancellationToken ct = default)
    {
        return await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt != null)
            .Include(a => a.Quiz)
            .OrderByDescending(a => a.CompletedAt)
            .Select(a => new UserAttemptHistoryViewModel
            {
                AttemptId = a.Id,
                QuizTitle = a.Quiz.Title,
                Score = a.Score,
                TotalQuestions = a.TotalQuestions,
                CompletedAt = a.CompletedAt!.Value,
                Mode = a.Quiz.Mode
            })
            .ToListAsync(ct);
    }

    private async Task<QuizResultViewModel> BuildResultViewModelAsync(int attemptId, CancellationToken ct)
    {
        // Single query — no N+1. Question.Answers loaded so correct answer is resolved in memory.
        var attempt = await db.QuizAttempts
            .AsNoTracking()
            .Include(a => a.Quiz)
            .Include(a => a.AttemptAnswers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Answers)
            .Include(a => a.AttemptAnswers)
            .ThenInclude(aa => aa.SelectedAnswer)
            .FirstAsync(a => a.Id == attemptId, ct);

        var answerDetails = attempt.AttemptAnswers
            .OrderBy(aa => aa.Question.DisplayOrder)
            .Select(aa => new ResultAnswerViewModel
            {
                QuestionText = aa.Question.Text,
                SelectedAnswerText = aa.SelectedAnswer.Text,
                CorrectAnswerText = aa.Question.CorrectAnswer?.Text ?? string.Empty,
                IsCorrect = aa.IsCorrect
            })
            .ToList();

        return new QuizResultViewModel
        {
            AttemptId = attempt.Id,
            QuizTitle = attempt.Quiz.Title,
            Score = attempt.Score,
            TotalQuestions = attempt.TotalQuestions,
            Mode = attempt.Quiz.Mode,
            PassingScorePercent = attempt.Quiz.PassingScorePercent,
            Answers = answerDetails
        };
    }
}