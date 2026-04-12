namespace SchedLex_Test.DTOs.Admin;

public class DemoDataResetResultDto
{
    public int RemovedUsers { get; set; }
    public int RemovedHearings { get; set; }
    public int RemovedParticipants { get; set; }
    public int RemovedCourtCases { get; set; }
    public int RemovedCaseDefenders { get; set; }
    public int RemovedCourtrooms { get; set; }
    public int RemovedAvailabilityBlocks { get; set; }
    public int RemovedCourtroomAvailabilityBlocks { get; set; }
    public int SeededUsers { get; set; }
    public int SeededParticipants { get; set; }
    public int SeededCourtrooms { get; set; }
    public int SeededCourtCases { get; set; }
    public int SeededAvailabilityBlocks { get; set; }
    public int SeededCourtroomAvailabilityBlocks { get; set; }
    public int PreservedAdminUserId { get; set; }
    public string PreservedAdminEmail { get; set; } = string.Empty;
}
