namespace SchedLex_Test.Models;

public class CaseDefender
{
    public int Id { get; set; }

    public int CaseId { get; set; }
    public CourtCase? Case { get; set; }

    public int DefenderId { get; set; }
    public Participant? Defender { get; set; }
}
