using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.DTOs.CourtroomAvailability;

public class CourtroomAvailabilityCreateUpdateDto : IValidatableObject
{
    [Required]
    public int CourtroomId { get; set; }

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

public class CourtroomAvailabilityDto : CourtroomAvailabilityCreateUpdateDto
{
    public int Id { get; set; }
    public string CourtroomName { get; set; } = string.Empty;
}
