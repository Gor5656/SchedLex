using System.ComponentModel.DataAnnotations;
using SchedLex_Test.DTOs.AvailabilityBlocks;
using SchedLex_Test.DTOs.Hearings;

namespace SchedLex_Test.DTOs.Defender;

public class DefenderAvailabilityCreateUpdateDto : IValidatableObject
{
    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult("EndTime must be after StartTime.", new[] { nameof(EndTime) });
        }
    }
}

public class DefenderAvailabilityDto : AvailabilityBlockDto
{
}

public class DefenderHearingDto : HearingDto
{
}
