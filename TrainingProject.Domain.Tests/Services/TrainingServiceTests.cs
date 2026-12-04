using Microsoft.Extensions.Logging.Abstractions;
using TrainingProject.Contracts;
using TrainingProject.Domain.Models.Domain;
using TrainingProject.Domain.Services;
using TrainingProject.Domain.Tests.Infrastructure;

namespace TrainingProject.Domain.Tests.Services;

public class TrainingServiceTests : DomainTestBase
{
    private readonly TrainingService _svc;

    public TrainingServiceTests()
    {
        _svc = new TrainingService(Db, Cache, NullLogger<TrainingService>.Instance, new NullTrainingEventPublisher());
    }

    [Fact]
    public async Task GetActiveTrainingsAsync_ReturnsPublished_ExcludesDraft()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);

        var result = await _svc.GetActiveTrainingsAsync();

        result.Should().ContainSingle(q => q.Title == seed.PublishedTraining.Title);
        result.Should().NotContain(q => q.Title == seed.DraftTraining.Title);
    }

    [Fact]
    public async Task GetActiveTrainingsAsync_ExcludesFuturePublishedAt()
    {
        Db.Trainings.Add(new Training
        {
            Title = "Future Training",
            CreatedByUserId = "u1",
            CreatedByEmail = "u@test.local",
            CreatedAt = DateTime.UtcNow,
            PublishedAt = DateTime.UtcNow.AddDays(1)
        });
        await Db.SaveChangesAsync();

        var result = await _svc.GetActiveTrainingsAsync();

        result.Should().NotContain(q => q.Title == "Future Training");
    }

    [Fact]
    public async Task StartAttemptAsync_Published_ReturnsViewModel()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);

        var result = await _svc.StartAttemptAsync(seed.PublishedTraining.Id, seed.User.Id);

        result.Should().NotBeNull();
        result!.TrainingTitle.Should().Be(seed.PublishedTraining.Title);
        result.Questions.Should().HaveCount(2);
    }

    [Fact]
    public async Task StartAttemptAsync_Draft_ReturnsNull()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);

        var result = await _svc.StartAttemptAsync(seed.DraftTraining.Id, seed.User.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task SubmitAttemptAsync_AllCorrect_ScoreEqualsTotal()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        var takeVm = await _svc.StartAttemptAsync(seed.PublishedTraining.Id, seed.User.Id);
        var submission = new SubmitTrainingViewModel
        {
            AttemptId = takeVm!.AttemptId,
            Selections = seed.QuestionIds
                .Zip(seed.CorrectAnswerIds,
                    (q, a) => new QuestionAnswerSelection { QuestionId = q, SelectedAnswerId = a })
                .ToList()
        };

        var result = await _svc.SubmitAttemptAsync(submission, seed.User.Id);

        result.Should().NotBeNull();
        result!.Score.Should().Be(2);
        result.TotalQuestions.Should().Be(2);
    }

    [Fact]
    public async Task SubmitAttemptAsync_AllWrong_ScoreIsZero()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        var takeVm = await _svc.StartAttemptAsync(seed.PublishedTraining.Id, seed.User.Id);
        var submission = new SubmitTrainingViewModel
        {
            AttemptId = takeVm!.AttemptId,
            Selections = seed.QuestionIds
                .Zip(seed.WrongAnswerIds,
                    (q, a) => new QuestionAnswerSelection { QuestionId = q, SelectedAnswerId = a })
                .ToList()
        };

        var result = await _svc.SubmitAttemptAsync(submission, seed.User.Id);

        result!.Score.Should().Be(0);
    }

    [Fact]
    public async Task GetResultAsync_CompletedAttempt_ReturnsResult()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        var takeVm = await _svc.StartAttemptAsync(seed.PublishedTraining.Id, seed.User.Id);
        var submission = new SubmitTrainingViewModel
        {
            AttemptId = takeVm!.AttemptId,
            Selections = seed.QuestionIds
                .Zip(seed.CorrectAnswerIds,
                    (q, a) => new QuestionAnswerSelection { QuestionId = q, SelectedAnswerId = a })
                .ToList()
        };
        await _svc.SubmitAttemptAsync(submission, seed.User.Id);

        var result = await _svc.GetResultAsync(takeVm.AttemptId, seed.User.Id);

        result.Should().NotBeNull();
        result!.AttemptId.Should().Be(takeVm.AttemptId);
    }

    [Fact]
    public async Task GetResultAsync_WrongUser_ReturnsNull()
    {
        var seed = await DomainTestSeeder.SeedAsync(Db);
        var takeVm = await _svc.StartAttemptAsync(seed.PublishedTraining.Id, seed.User.Id);
        var submission = new SubmitTrainingViewModel
        {
            AttemptId = takeVm!.AttemptId,
            Selections = seed.QuestionIds
                .Zip(seed.CorrectAnswerIds,
                    (q, a) => new QuestionAnswerSelection { QuestionId = q, SelectedAnswerId = a })
                .ToList()
        };
        await _svc.SubmitAttemptAsync(submission, seed.User.Id);

        var result = await _svc.GetResultAsync(takeVm.AttemptId, "wrong-user-id");

        result.Should().BeNull();
    }

    [Theory]
    [InlineData(10, 10, "Excellent")]
    [InlineData(9, 10, "Excellent")]
    [InlineData(7, 10, "Good")]
    [InlineData(5, 10, "Pass")]
    [InlineData(4, 10, "Needs Improvement")]
    public void TrainingResultViewModel_Grade_CorrectLabel(int score, int total, string expectedGrade)
    {
        var vm = new TrainingResultViewModel { Score = score, TotalQuestions = total };
        vm.Grade.Should().Be(expectedGrade);
    }
}