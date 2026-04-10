using System.ComponentModel.DataAnnotations;
using SchedLex_Test.Models;

namespace SchedLex_Test.DTOs.CourtCases;

public class CourtCaseCreateUpdateDto : IValidatableObject
{
    [Required]
    [MaxLength(50)]
    public string CaseNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(30, 480)]
    public int DurationMinutes { get; set; }

    [Required]
    public CasePriority Priority { get; set; }

    [Required]
    public int JudgeId { get; set; }

    [Required]
    public int ProsecutorId { get; set; }

    [Required]
    public List<int> DefenderIds { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DefenderIds.Count == 0)
        {
            yield return new ValidationResult("At least one defender is required.", new[] { nameof(DefenderIds) });
        }
    }
}

public class CaseParticipantsUpdateDto : IValidatableObject
{
    [Required]
    public int JudgeId { get; set; }

    [Required]
    public int ProsecutorId { get; set; }

    [Required]
    public List<int> DefenderIds { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DefenderIds.Count == 0)
        {
            yield return new ValidationResult("At least one defender is required.", new[] { nameof(DefenderIds) });
        }
    }
}

public class AddDefenderDto
{
    [Required]
    public int DefenderId { get; set; }
}

public class ParticipantConflictWarningDto
{
    public int HearingId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class CourtCaseDto : CourtCaseCreateUpdateDto
{
    public int Id { get; set; }
    public string JudgeName { get; set; } = string.Empty;
    public string ProsecutorName { get; set; } = string.Empty;
    public List<string> DefenderNames { get; set; } = [];
    public string DefenderNamesDisplay => string.Join(", ", DefenderNames);
    public List<ParticipantConflictWarningDto> ConflictWarnings { get; set; } = [];
}
