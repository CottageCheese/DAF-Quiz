using System.ComponentModel.DataAnnotations;

namespace QuizProject.Contracts;

public class UpdateQuizRequest
{
    [Required][MaxLength(200)] public string Title { get; set; } = string.Empty;

    [MaxLength(1000)] public string? Description { get; set; }

    public DateTime? PublishedAt { get; set; }

    public QuizMode Mode { get; set; } = QuizMode.Competitive;

    [Range(1, 100)] public int? PassingScorePercent { get; set; }

    public bool AnonymousResults { get; set; }
}
