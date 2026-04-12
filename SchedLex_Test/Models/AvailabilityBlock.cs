using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class AvailabilityBlock
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser? User { get; set; }

    public int ParticipantId { get; set; }
    public Participant? Participant { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;
}
