using System.ComponentModel.DataAnnotations;
using SchedLex_Test.Models;

namespace SchedLex_Test.DTOs.Hearings;

public class HearingCreateUpdateDto : IValidatableObject
{
    [Required]
    public int CaseId { get; set; }

    [Required]
    public int CourtroomId { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [Required]
    public HearingStatus Status { get; set; } = HearingStatus.Scheduled;

    public bool OverrideConflicts { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult("EndTime must be after StartTime.", new[] { nameof(EndTime) });
        }
    }
}

public class HearingDto : HearingCreateUpdateDto
{
    public int Id { get; set; }
    public bool CanConfirm { get; set; }
    public string CaseTitle { get; set; } = string.Empty;
    public string CaseNumber { get; set; } = string.Empty;
    public string CourtroomName { get; set; } = string.Empty;
    public int? ScheduledByUserId { get; set; }
    public string ScheduledByUserName { get; set; } = string.Empty;
    public int? ReviewedByUserId { get; set; }
    public string ReviewedByUserName { get; set; } = string.Empty;
    public string ReviewNotes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
