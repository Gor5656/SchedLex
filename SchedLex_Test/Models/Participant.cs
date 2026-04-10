using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class Participant
{
    public int Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public ParticipantRole Role { get; set; }

    public ICollection<AvailabilityBlock> AvailabilityBlocks { get; set; } = new List<AvailabilityBlock>();
}
