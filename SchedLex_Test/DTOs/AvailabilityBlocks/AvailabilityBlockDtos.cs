using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.DTOs.AvailabilityBlocks;

public class AvailabilityBlockCreateUpdateDto : IValidatableObject
{
    private static readonly TimeSpan StartMin = TimeSpan.FromHours(9);
    private static readonly TimeSpan StartMax = TimeSpan.FromHours(17);
    private static readonly TimeSpan EndMin = TimeSpan.FromHours(10);
    private static readonly TimeSpan EndMax = TimeSpan.FromHours(18);

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime.Minute % 15 != 0 || StartTime.Second != 0)
        {
            yield return new ValidationResult("StartTime must be on a 15-minute interval.", new[] { nameof(StartTime) });
        }

        if (EndTime.Minute % 15 != 0 || EndTime.Second != 0)
        {
            yield return new ValidationResult("EndTime must be on a 15-minute interval.", new[] { nameof(EndTime) });
        }

        if (StartTime.TimeOfDay < StartMin || StartTime.TimeOfDay > StartMax)
        {
            yield return new ValidationResult("StartTime must be between 09:00 and 17:00.", new[] { nameof(StartTime) });
        }

        if (EndTime.TimeOfDay < EndMin || EndTime.TimeOfDay > EndMax)
        {
            yield return new ValidationResult("EndTime must be between 10:00 and 18:00.", new[] { nameof(EndTime) });
        }

        if (EndTime <= StartTime)
        {
            yield return new ValidationResult("EndTime must be after StartTime.", new[] { nameof(EndTime) });
        }
    }
}

public class AvailabilityBlockDto : AvailabilityBlockCreateUpdateDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
}
