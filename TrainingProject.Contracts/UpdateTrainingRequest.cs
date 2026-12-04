using System.ComponentModel.DataAnnotations;

namespace TrainingProject.Contracts;

public class UpdateTrainingRequest
{
    [Required][MaxLength(200)] public string Title { get; set; } = string.Empty;

    [MaxLength(1000)] public string? Description { get; set; }

    public DateTime? PublishedAt { get; set; }

    public TrainingMode Mode { get; set; } = TrainingMode.Competitive;

    [Range(1, 100)] public int? PassingScorePercent { get; set; }

    public bool AnonymousResults { get; set; }
}
