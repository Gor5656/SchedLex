using System.ComponentModel.DataAnnotations;
using SchedLex_Test.DTOs.Hearings;

namespace SchedLex_Test.DTOs.Scheduling;

public class FindSlotsRequestDto : IValidatableObject
{
    [Required]
    public int CaseId { get; set; }

    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ToDate < FromDate)
        {
            yield return new ValidationResult("ToDate must be on or after FromDate.", new[] { nameof(ToDate) });
        }
    }
}

public class AvailableSlotDto
{
    public int CourtroomId { get; set; }
    public string CourtroomName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

public class FindSlotsResponseDto
{
    public IReadOnlyList<AvailableSlotDto> Slots { get; set; } = [];
    public string? Message { get; set; }
    public IReadOnlyList<AvailableSlotDto> SuggestedSlots { get; set; } = [];
}

public class ScheduleHearingRequestDto : IValidatableObject
{
    [Required]
    public int CaseId { get; set; }

    [Required]
    public int CourtroomId { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    public bool OverrideConflicts { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime == default)
        {
            yield return new ValidationResult("StartTime is required.", new[] { nameof(StartTime) });
        }
    }
}

public class SchedulingResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public HearingDto? Hearing { get; set; }
}
