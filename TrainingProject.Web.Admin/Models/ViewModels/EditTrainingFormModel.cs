using System.ComponentModel.DataAnnotations;
using TrainingProject.Contracts;

namespace TrainingProject.Web.Admin.Models.ViewModels;

public class EditTrainingFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)] public string? Description { get; set; }

    [Display(Name = "Publish Date (UTC)")] public DateTime? PublishedAt { get; set; }

    [Display(Name = "Training mode")] public TrainingMode Mode { get; set; } = TrainingMode.Training;

    [Display(Name = "Passing score (%)")]
    [Range(1, 100, ErrorMessage = "Passing score must be between 1 and 100.")]
    public int? PassingScorePercent { get; set; }

    [Display(Name = "Anonymous responses")]
    public bool AnonymousResults { get; set; }

    public bool ModeLocked { get; set; }
}
