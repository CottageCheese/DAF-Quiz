using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using QuizProject.Contracts;
using QuizProject.Domain.Data;
using QuizProject.Domain.Exceptions;
using QuizProject.Domain.Models.Domain;

namespace QuizProject.Domain.Services;

public class AdminQuizService(ApplicationDbContext db, IDistributedCache cache, ILogger<AdminQuizService> logger)
    : IAdminQuizService
{
    public async Task<PagedResult<AdminQuizListViewModel>> GetAllQuizzesAsync(int page = 1, int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = db.Quizzes.AsNoTracking();
        var total = await query.CountAsync(ct);

        var items = await query
            .Select(q => new AdminQuizListViewModel
            {
                Id = q.Id,
                Title = q.Title,
                Description = q.Description,
                CreatedAt = q.CreatedAt,
                CreatedByEmail = q.CreatedByEmail,
                PublishedAt = q.PublishedAt,
                IsPublished = q.PublishedAt != null && q.PublishedAt <= DateTime.UtcNow,
                QuestionCount = q.Questions.Count(),
                Mode = q.Mode,
                PassingScorePercent = q.PassingScorePercent,
                AnonymousResults = q.AnonymousResults
            })
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AdminQuizListViewModel>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<AdminQuizDetailViewModel?> GetQuizDetailAsync(int quizId, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions.OrderBy(qu => qu.DisplayOrder))
            .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(q => q.Id == quizId, ct);

        if (quiz is null) return null;

        var hasAttempts = await db.QuizAttempts.AnyAsync(a => a.QuizId == quizId, ct);
        return MapToDetail(quiz, hasAttempts);
    }

    public async Task<AdminQuizDetailViewModel> CreateQuizAsync(
        CreateQuizRequest request, string userId, string userEmail, CancellationToken ct = default)
    {
        // Training-only deployment: force Training mode on create regardless of request.
        var mode = QuizMode.Training;
        ValidateModeConfig(mode, request.PassingScorePercent);

        var quiz = new Quiz
        {
            Title = request.Title,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId,
            CreatedByEmail = userEmail,
            Mode = mode,
            PassingScorePercent = request.PassingScorePercent,
            AnonymousResults = false
        };

        db.Add(quiz);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Quiz {QuizId} created by {UserEmail}", quiz.Id, userEmail);
        return MapToDetail(quiz, modeLocked: false);
    }

    public async Task<AdminQuizDetailViewModel?> UpdateQuizAsync(int quizId, UpdateQuizRequest request,
        CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Questions.OrderBy(qu => qu.DisplayOrder))
            .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(q => q.Id == quizId, ct);

        if (quiz is null) return null;

        var hasAttempts = await db.QuizAttempts.AnyAsync(a => a.QuizId == quizId, ct);
        if (hasAttempts && quiz.Mode != request.Mode)
            throw new DomainValidationException("Quiz mode cannot be changed once attempts have been submitted.");

        ValidateModeConfig(request.Mode, request.PassingScorePercent);

        quiz.Title = request.Title;
        quiz.Description = request.Description;
        quiz.PublishedAt = request.PublishedAt;
        quiz.Mode = request.Mode;
        quiz.PassingScorePercent = request.Mode == QuizMode.Training ? request.PassingScorePercent : null;
        quiz.AnonymousResults = request.Mode == QuizMode.Survey && request.AnonymousResults;

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(QuizService.ActiveQuizzesCacheKey);
        logger.LogInformation("Quiz {QuizId} updated", quizId);
        return MapToDetail(quiz, hasAttempts);
    }

    private static void ValidateModeConfig(QuizMode mode, int? passingScorePercent)
    {
        if (mode == QuizMode.Training && passingScorePercent is null)
            throw new DomainValidationException("Passing score is required for Training mode.");
    }

    public async Task<bool> DeleteQuizAsync(int quizId, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == quizId, ct);
        if (quiz is null) return false;

        var questionIds = quiz.Questions.Select(q => q.Id).ToList();
        await db.QuizAttemptAnswers
            .Where(aa => questionIds.Contains(aa.QuestionId))
            .ExecuteDeleteAsync(ct);

        await db.QuizAttempts
            .Where(a => a.QuizId == quizId)
            .ExecuteDeleteAsync(ct);

        db.Remove(quiz);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(QuizService.ActiveQuizzesCacheKey);
        logger.LogInformation("Quiz {QuizId} deleted", quizId);
        return true;
    }

    public async Task<AdminQuestionViewModel> AddQuestionAsync(int quizId, UpsertQuestionRequest request,
        CancellationToken ct = default)
    {
        if (!request.Answers.Any(a => a.IsCorrect))
            throw new DomainValidationException("At least one answer must be marked as correct.");

        var question = new Question
        {
            QuizId = quizId,
            Text = request.Text,
            DisplayOrder = request.DisplayOrder,
            Answers = request.Answers.Select(a => new Answer
            {
                Text = a.Text,
                IsCorrect = a.IsCorrect
            }).ToList()
        };

        db.Add(question);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(QuizService.ActiveQuizzesCacheKey);
        logger.LogInformation("Question {QuestionId} added to quiz {QuizId}", question.Id, quizId);
        return MapToQuestion(question);
    }

    public async Task<AdminQuestionViewModel?> UpdateQuestionAsync(int questionId, UpsertQuestionRequest request,
        CancellationToken ct = default)
    {
        if (!request.Answers.Any(a => a.IsCorrect))
            throw new DomainValidationException("At least one answer must be marked as correct.");

        var question = await db.Questions
            .Include(q => q.Answers)
            .FirstOrDefaultAsync(q => q.Id == questionId, ct);

        if (question is null) return null;

        question.Text = request.Text;
        question.DisplayOrder = request.DisplayOrder;

        // Remove attempt answers referencing this question before replacing answers
        await db.QuizAttemptAnswers
            .Where(aa => aa.QuestionId == questionId)
            .ExecuteDeleteAsync(ct);

        // Remove old answers and replace with new set
        db.RemoveRange(question.Answers);

        question.Answers = request.Answers.Select(a => new Answer
        {
            QuestionId = questionId,
            Text = a.Text,
            IsCorrect = a.IsCorrect
        }).ToList();

        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(QuizService.ActiveQuizzesCacheKey);
        logger.LogInformation("Question {QuestionId} updated", questionId);
        return MapToQuestion(question);
    }

    public async Task<bool> DeleteQuestionAsync(int questionId, CancellationToken ct = default)
    {
        var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == questionId, ct);
        if (question is null) return false;

        await db.QuizAttemptAnswers
            .Where(aa => aa.QuestionId == questionId)
            .ExecuteDeleteAsync(ct);

        db.Remove(question);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(QuizService.ActiveQuizzesCacheKey);
        logger.LogInformation("Question {QuestionId} deleted", questionId);
        return true;
    }

    public async Task<SurveyResultsViewModel?> GetSurveyResultsAsync(int quizId, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions.OrderBy(qu => qu.DisplayOrder))
            .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(q => q.Id == quizId, ct);

        if (quiz is null || quiz.Mode != QuizMode.Survey) return null;

        var questionIds = quiz.Questions.Select(q => q.Id).ToList();

        var counts = await db.QuizAttemptAnswers
            .AsNoTracking()
            .Where(aa => questionIds.Contains(aa.QuestionId) && aa.Attempt.CompletedAt != null)
            .GroupBy(aa => new { aa.QuestionId, aa.SelectedAnswerId })
            .Select(g => new { g.Key.QuestionId, g.Key.SelectedAnswerId, Count = g.Count() })
            .ToListAsync(ct);

        var responseCount = await db.QuizAttempts
            .AsNoTracking()
            .CountAsync(a => a.QuizId == quizId && a.CompletedAt != null, ct);

        return new SurveyResultsViewModel
        {
            QuizId = quiz.Id,
            QuizTitle = quiz.Title,
            ResponseCount = responseCount,
            AnonymousResults = quiz.AnonymousResults,
            Questions = quiz.Questions.Select(q =>
            {
                var qCounts = counts.Where(c => c.QuestionId == q.Id).ToList();
                var total = qCounts.Sum(c => c.Count);
                return new SurveyQuestionResult
                {
                    QuestionId = q.Id,
                    QuestionText = q.Text,
                    DisplayOrder = q.DisplayOrder,
                    TotalResponses = total,
                    Answers = q.Answers.Select(a =>
                    {
                        var count = qCounts.FirstOrDefault(c => c.SelectedAnswerId == a.Id)?.Count ?? 0;
                        return new SurveyAnswerResult
                        {
                            AnswerId = a.Id,
                            AnswerText = a.Text,
                            Count = count,
                            Percentage = total == 0 ? 0 : Math.Round(count * 100.0 / total, 1)
                        };
                    }).ToList()
                };
            }).ToList()
        };
    }

    public async Task<TrainingResultsViewModel?> GetTrainingResultsAsync(int quizId, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == quizId, ct);

        if (quiz is null || quiz.Mode != QuizMode.Training) return null;

        var threshold = quiz.PassingScorePercent ?? 0;

        var attempts = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.QuizId == quizId && a.CompletedAt != null)
            .Select(a => new
            {
                a.UserId,
                UserEmail = a.User.Email ?? string.Empty,
                a.Score,
                a.TotalQuestions,
                a.CompletedAt
            })
            .ToListAsync(ct);

        var users = attempts
            .GroupBy(a => a.UserId)
            .Select(g =>
            {
                var best = g.OrderByDescending(a => a.TotalQuestions == 0 ? 0 : a.Score * 100.0 / a.TotalQuestions)
                            .First();
                var bestPct = best.TotalQuestions == 0
                    ? 0
                    : Math.Round(best.Score * 100.0 / best.TotalQuestions, 1);
                var passed = bestPct >= threshold;
                var firstPassed = g
                    .Where(a => a.TotalQuestions > 0 && a.Score * 100.0 / a.TotalQuestions >= threshold)
                    .OrderBy(a => a.CompletedAt)
                    .FirstOrDefault()?.CompletedAt;

                return new TrainingUserResult
                {
                    UserId = g.Key,
                    UserEmail = g.First().UserEmail,
                    AttemptCount = g.Count(),
                    BestScore = best.Score,
                    TotalQuestions = best.TotalQuestions,
                    BestPercentage = bestPct,
                    HasPassed = passed,
                    LastAttemptAt = g.Max(a => a.CompletedAt!.Value),
                    FirstPassedAt = firstPassed
                };
            })
            .OrderByDescending(u => u.HasPassed)
            .ThenByDescending(u => u.BestPercentage)
            .ThenBy(u => u.UserEmail)
            .ToList();

        return new TrainingResultsViewModel
        {
            QuizId = quiz.Id,
            QuizTitle = quiz.Title,
            PassingScorePercent = threshold,
            TotalAttempts = attempts.Count,
            PassCount = users.Count(u => u.HasPassed),
            FailCount = users.Count(u => !u.HasPassed),
            UniqueUserCount = users.Count,
            UniquePassedUserCount = users.Count(u => u.HasPassed),
            Users = users
        };
    }

    private static AdminQuizDetailViewModel MapToDetail(Quiz quiz, bool modeLocked)
    {
        return new AdminQuizDetailViewModel
        {
            Id = quiz.Id,
            Title = quiz.Title,
            Description = quiz.Description,
            CreatedAt = quiz.CreatedAt,
            CreatedByEmail = quiz.CreatedByEmail,
            PublishedAt = quiz.PublishedAt,
            IsPublished = quiz.IsPublished,
            Mode = quiz.Mode,
            PassingScorePercent = quiz.PassingScorePercent,
            AnonymousResults = quiz.AnonymousResults,
            ModeLocked = modeLocked,
            Questions = quiz.Questions
                .OrderBy(q => q.DisplayOrder)
                .Select(MapToQuestion)
                .ToList()
        };
    }

    private static AdminQuestionViewModel MapToQuestion(Question q)
    {
        return new AdminQuestionViewModel
        {
            Id = q.Id,
            Text = q.Text,
            DisplayOrder = q.DisplayOrder,
            Answers = q.Answers.Select(a => new AdminAnswerViewModel
            {
                Id = a.Id,
                Text = a.Text,
                IsCorrect = a.IsCorrect
            }).ToList()
        };
    }
}