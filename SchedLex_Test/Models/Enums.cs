namespace SchedLex_Test.Models;

public enum ParticipantRole
{
    Judge = 1,
    Prosecutor = 2,
    Defender = 3
}

public enum CasePriority
{
    Low = 1,
    Medium = 2,
    High = 3
}

public enum HearingStatus
{
    Scheduled = 1,
    PendingReview = 2,
    Approved = 3,
    Rejected = 4,
    Completed = 5,
    Cancelled = 6,
    Conflict = 7
}

public enum UserRole
{
    Admin = 1,
    Judge = 2,
    Assistant = 3,
    Defender = 4,
    Prosecutor = 5
}
