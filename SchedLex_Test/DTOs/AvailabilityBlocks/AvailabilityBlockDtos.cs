using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.DTOs.AvailabilityBlocks;

public class AvailabilityBlockCreateUpdateDto : IValidatableObject
{
    [Required]
    public int ParticipantId { get; set; }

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

public class AvailabilityBlockDto : AvailabilityBlockCreateUpdateDto
{
    public int Id { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantRole { get; set; } = string.Empty;
}
