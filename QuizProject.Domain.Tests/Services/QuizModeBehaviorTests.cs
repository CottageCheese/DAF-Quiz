using Microsoft.Extensions.Logging.Abstractions;
using QuizProject.Contracts;
using QuizProject.Domain.Exceptions;
using QuizProject.Domain.Models.Domain;
using QuizProject.Domain.Services;
using QuizProject.Domain.Tests.Infrastructure;

namespace QuizProject.Domain.Tests.Services;

public class QuizModeBehaviorTests : DomainTestBase
{
    private readonly AdminQuizService _admin;
    private readonly LeaderboardService _leaderboard;

    public QuizModeBehaviorTests()
    {
        _admin = new AdminQuizService(Db, Cache, NullLogger<AdminQuizService>.Instance);
        _leaderboard = new LeaderboardService(Db, Cache, NullLogger<LeaderboardService>.Instance);
    }

    // --- ValidateModeConfig ---

    [Fact]
    public async Task CreateQuizAsync_TrainingWithoutPassingScore_Throws()
    {
        var request = new CreateQuizRequest
        {
            Title = "T",
            Mode = QuizMode.Training,
            PassingScorePercent = null
        };

        var act = () => _admin.CreateQuizAsync(request, "u", "e@t.local");

        await act.Should().ThrowAsync<DomainValidationException>();
    }

    [Fact]
    public async Task CreateQuizAsync_SurveyIgnoresPassingScore()
    {
        var request = new CreateQuizRequest
        {
            Title = "S",
            Mode = QuizMode.Survey,
            PassingScorePercent = 80,
            AnonymousResults = true
        };

        var result = await _admin.CreateQuizAsync(request, "u", "e@t.local");

        result.Mode.Should().Be(QuizMode.Survey);
        result.PassingScorePercent.Should().BeNull();
        result.AnonymousResults.Should().BeTrue();
    }

    [Fact]
    public async Task CreateQuizAsync_CompetitiveIgnoresAnonymousResults()
    {
        var request = new CreateQuizRequest
        {
            Title = "C",
            Mode = QuizMode.Competitive,
            AnonymousResults = true
        };

        var result = await _admin.CreateQuizAsync(request, "u", "e@t.local");

        result.AnonymousResults.Should().BeFalse();
    }

    // --- Mode immutability once attempts exist ---

    [Fact]
    public async Task UpdateQuizAsync_ChangingModeAfterAttempts_Throws()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Score = 1,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var act = () => _admin.UpdateQuizAsync(seed.PublishedQuiz.Id, new UpdateQuizRequest
        {
            Title = seed.PublishedQuiz.Title,
            Mode = QuizMode.Survey
        });

        await act.Should().ThrowAsync<DomainValidationException>();
    }

    [Fact]
    public async Task UpdateQuizAsync_SameModeAfterAttempts_Succeeds()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Score = 1,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var result = await _admin.UpdateQuizAsync(seed.PublishedQuiz.Id, new UpdateQuizRequest
        {
            Title = "Renamed",
            Mode = QuizMode.Competitive
        });

        result.Should().NotBeNull();
        result!.Title.Should().Be("Renamed");
        result.ModeLocked.Should().BeTrue();
    }

    // --- Survey aggregation ---

    [Fact]
    public async Task GetSurveyResultsAsync_NonSurveyMode_ReturnsNull()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);

        var result = await _admin.GetSurveyResultsAsync(seed.PublishedQuiz.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSurveyResultsAsync_AggregatesAnswerCountsAndPercentages()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Survey;
        await Db.SaveChangesAsync();

        // 3 completed attempts: 2 pick correct[0], 1 picks wrong[0]
        var user2 = NewUser("u2@test.local");
        var user3 = NewUser("u3@test.local");
        Db.Users.AddRange(user2, user3);
        await Db.SaveChangesAsync();

        foreach (var (userId, selected) in new[]
                 {
                     (seed.User.Id, seed.CorrectAnswerIds[0]),
                     (user2.Id, seed.CorrectAnswerIds[0]),
                     (user3.Id, seed.WrongAnswerIds[0])
                 })
        {
            var attempt = new QuizAttempt
            {
                UserId = userId,
                QuizId = seed.PublishedQuiz.Id,
                StartedAt = DateTime.UtcNow.AddMinutes(-1),
                CompletedAt = DateTime.UtcNow,
                Score = 1,
                TotalQuestions = 2
            };
            Db.QuizAttempts.Add(attempt);
            await Db.SaveChangesAsync();
            Db.QuizAttemptAnswers.Add(new QuizAttemptAnswer
            {
                AttemptId = attempt.Id,
                QuestionId = seed.QuestionIds[0],
                SelectedAnswerId = selected
            });
            await Db.SaveChangesAsync();
        }

        var result = await _admin.GetSurveyResultsAsync(seed.PublishedQuiz.Id);

        result.Should().NotBeNull();
        result!.ResponseCount.Should().Be(3);
        var q = result.Questions.First(x => x.QuestionId == seed.QuestionIds[0]);
        q.TotalResponses.Should().Be(3);
        var correctRow = q.Answers.First(a => a.AnswerId == seed.CorrectAnswerIds[0]);
        correctRow.Count.Should().Be(2);
        correctRow.Percentage.Should().Be(66.7);
        var wrongRow = q.Answers.First(a => a.AnswerId == seed.WrongAnswerIds[0]);
        wrongRow.Count.Should().Be(1);
        wrongRow.Percentage.Should().Be(33.3);
    }

    [Fact]
    public async Task GetSurveyResultsAsync_IgnoresIncompleteAttempts()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Survey;
        await Db.SaveChangesAsync();

        var attempt = new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow,
            CompletedAt = null,
            Score = 0,
            TotalQuestions = 2
        };
        Db.QuizAttempts.Add(attempt);
        await Db.SaveChangesAsync();
        Db.QuizAttemptAnswers.Add(new QuizAttemptAnswer
        {
            AttemptId = attempt.Id,
            QuestionId = seed.QuestionIds[0],
            SelectedAnswerId = seed.CorrectAnswerIds[0]
        });
        await Db.SaveChangesAsync();

        var result = await _admin.GetSurveyResultsAsync(seed.PublishedQuiz.Id);

        result!.ResponseCount.Should().Be(0);
        result.Questions.Should().OnlyContain(q => q.TotalResponses == 0);
    }

    // --- Training aggregation ---

    [Fact]
    public async Task GetTrainingResultsAsync_NonTrainingMode_ReturnsNull()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);

        var result = await _admin.GetTrainingResultsAsync(seed.PublishedQuiz.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetTrainingResultsAsync_DerivesPassFailFromThreshold()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        await Db.SaveChangesAsync();

        var passer = NewUser("passer@test.local");
        var failer = NewUser("failer@test.local");
        Db.Users.AddRange(passer, failer);
        await Db.SaveChangesAsync();

        // Passer: 2/2 = 100%
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = passer.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-2),
            CompletedAt = DateTime.UtcNow,
            Score = 2,
            TotalQuestions = 2
        });
        // Failer: 1/2 = 50% (below 70)
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = failer.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-1),
            CompletedAt = DateTime.UtcNow,
            Score = 1,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var result = await _admin.GetTrainingResultsAsync(seed.PublishedQuiz.Id);

        result.Should().NotBeNull();
        result!.PassingScorePercent.Should().Be(70);
        result.UniqueUserCount.Should().Be(2);
        result.UniquePassedUserCount.Should().Be(1);
        result.PassCount.Should().Be(1);
        result.FailCount.Should().Be(1);

        var passerRow = result.Users.First(u => u.UserEmail == "passer@test.local");
        passerRow.HasPassed.Should().BeTrue();
        passerRow.BestPercentage.Should().Be(100);
        passerRow.FirstPassedAt.Should().NotBeNull();

        var failerRow = result.Users.First(u => u.UserEmail == "failer@test.local");
        failerRow.HasPassed.Should().BeFalse();
        failerRow.FirstPassedAt.Should().BeNull();
    }

    [Fact]
    public async Task GetTrainingResultsAsync_UsesBestAttemptPerUser()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        await Db.SaveChangesAsync();

        // First attempt fails, second passes
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            CompletedAt = DateTime.UtcNow.AddMinutes(-9),
            Score = 1,
            TotalQuestions = 2
        });
        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-2),
            CompletedAt = DateTime.UtcNow.AddMinutes(-1),
            Score = 2,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var result = await _admin.GetTrainingResultsAsync(seed.PublishedQuiz.Id);

        var row = result!.Users.Single();
        row.AttemptCount.Should().Be(2);
        row.BestPercentage.Should().Be(100);
        row.HasPassed.Should().BeTrue();
    }

    // --- GetActiveQuizzesForUserAsync ---

    [Fact]
    public async Task GetActiveQuizzesForUserAsync_NoAttempts_FlagsAllFalse()
    {
        await DomainTestSeeder.SeedAsync(Db);
        var quizSvc = NewQuizService();

        var result = await quizSvc.GetActiveQuizzesForUserAsync("some-user");

        result.Should().OnlyContain(q => !q.UserHasCompleted && !q.UserHasPassed);
    }

    [Fact]
    public async Task GetActiveQuizzesForUserAsync_CompetitiveAttempt_SetsCompletedFlag()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        var attempt = CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 1, 2);
        Db.QuizAttempts.Add(attempt);
        await Db.SaveChangesAsync();

        var result = await NewQuizService().GetActiveQuizzesForUserAsync(seed.User.Id);

        var quiz = result.Single(q => q.Id == seed.PublishedQuiz.Id);
        quiz.UserHasCompleted.Should().BeTrue();
        quiz.UserHasPassed.Should().BeTrue(); // Competitive: no threshold → 0 default
        quiz.UserBestAttemptId.Should().Be(attempt.Id);
    }

    [Fact]
    public async Task GetActiveQuizzesForUserAsync_TrainingFailure_PassedIsFalse()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 1, 2));
        await Db.SaveChangesAsync();

        var result = await NewQuizService().GetActiveQuizzesForUserAsync(seed.User.Id);

        var quiz = result.Single(q => q.Id == seed.PublishedQuiz.Id);
        quiz.UserHasCompleted.Should().BeTrue();
        quiz.UserHasPassed.Should().BeFalse();
    }

    [Fact]
    public async Task GetActiveQuizzesForUserAsync_DoesNotMutateCachedList()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 2, 2));
        await Db.SaveChangesAsync();

        var quizSvc = NewQuizService();
        _ = await quizSvc.GetActiveQuizzesForUserAsync(seed.User.Id);
        var pristine = await quizSvc.GetActiveQuizzesAsync();

        pristine.Should().OnlyContain(q => !q.UserHasCompleted && !q.UserHasPassed);
    }

    // --- Mode-aware retake rules (StartAttemptAsync) ---

    [Fact]
    public async Task StartAttemptAsync_Competitive_SecondAttempt_Throws()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 1, 2));
        await Db.SaveChangesAsync();

        var quizSvc = NewQuizService();
        var act = () => quizSvc.StartAttemptAsync(seed.PublishedQuiz.Id, seed.User.Id);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*already completed*");
    }

    [Fact]
    public async Task StartAttemptAsync_Survey_SecondAttempt_Throws()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Survey;
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 0, 2));
        await Db.SaveChangesAsync();

        var quizSvc = NewQuizService();
        var act = () => quizSvc.StartAttemptAsync(seed.PublishedQuiz.Id, seed.User.Id);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*already submitted*");
    }

    [Fact]
    public async Task StartAttemptAsync_Training_RetakeAllowedUntilPass()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        // Prior failed attempt (50%)
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 1, 2));
        await Db.SaveChangesAsync();

        var quizSvc = NewQuizService();
        var result = await quizSvc.StartAttemptAsync(seed.PublishedQuiz.Id, seed.User.Id);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task StartAttemptAsync_Training_AfterPass_Throws()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        // Passing attempt (100%)
        Db.QuizAttempts.Add(CompletedAttempt(seed.User.Id, seed.PublishedQuiz.Id, 2, 2));
        await Db.SaveChangesAsync();

        var quizSvc = NewQuizService();
        var act = () => quizSvc.StartAttemptAsync(seed.PublishedQuiz.Id, seed.User.Id);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*already passed*");
    }

    // --- Leaderboard filters to Competitive only ---

    [Fact]
    public async Task GetTopQuizzesAsync_ExcludesNonCompetitiveModes()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Training;
        seed.PublishedQuiz.PassingScorePercent = 70;
        await Db.SaveChangesAsync();

        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-1),
            CompletedAt = DateTime.UtcNow,
            Score = 2,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var result = await _leaderboard.GetTopQuizzesAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTopUsersAsync_ExcludesSurveyAttempts()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        seed.PublishedQuiz.Mode = QuizMode.Survey;
        await Db.SaveChangesAsync();

        Db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = seed.User.Id,
            QuizId = seed.PublishedQuiz.Id,
            StartedAt = DateTime.UtcNow.AddMinutes(-1),
            CompletedAt = DateTime.UtcNow,
            Score = 2,
            TotalQuestions = 2
        });
        await Db.SaveChangesAsync();

        var result = await _leaderboard.GetTopUsersAsync();

        result.Should().BeEmpty();
    }

    private QuizService NewQuizService() =>
        new(Db, Cache, NullLogger<QuizService>.Instance, new NullQuizEventPublisher());

    private static QuizAttempt CompletedAttempt(string userId, int quizId, int score, int total) => new()
    {
        UserId = userId,
        QuizId = quizId,
        StartedAt = DateTime.UtcNow.AddMinutes(-5),
        CompletedAt = DateTime.UtcNow.AddMinutes(-4),
        Score = score,
        TotalQuestions = total
    };

    private static ApplicationUser NewUser(string email) => new()
    {
        Id = Guid.NewGuid().ToString(),
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        DisplayName = email.Split('@')[0],
        SecurityStamp = Guid.NewGuid().ToString()
    };
}
