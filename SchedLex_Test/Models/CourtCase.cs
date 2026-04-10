using System.ComponentModel.DataAnnotations;

namespace SchedLex_Test.Models;

public class CourtCase
{
    public int Id { get; set; }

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

    public int JudgeId { get; set; }
    public Participant? Judge { get; set; }

    public int ProsecutorId { get; set; }
    public Participant? Prosecutor { get; set; }

    // Legacy compatibility column for existing SQLite demo databases. Public APIs use CaseDefenders.
    public int DefenderId { get; set; }

    public ICollection<Hearing> Hearings { get; set; } = new List<Hearing>();
    public ICollection<CaseDefender> CaseDefenders { get; set; } = new List<CaseDefender>();
}
