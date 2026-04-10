using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class Hearing
{
    public int Id { get; set; }

    public int CaseId { get; set; }
    public CourtCase? Case { get; set; }

    public int CourtroomId { get; set; }
    public Courtroom? Courtroom { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [Required]
    public HearingStatus Status { get; set; }

    public int? ScheduledByUserId { get; set; }
    public AppUser? ScheduledByUser { get; set; }

    public int? ReviewedByUserId { get; set; }
    public AppUser? ReviewedByUser { get; set; }

    [MaxLength(300)]
    public string ReviewNotes { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}
