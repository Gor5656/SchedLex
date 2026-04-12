using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Admin;
using SchedLex_Test.Models;

namespace SchedLex_Test.Services;

public interface IDemoDataResetService
{
    Task<DemoDataResetResultDto> ResetAsync(int? currentAdminUserId);
    Task<DemoDataResetResultDto> ResetAndSeedAsync(int? currentAdminUserId);
}

public class DemoDataResetService(AppDbContext dbContext, IPasswordHasher passwordHasher) : IDemoDataResetService
{
    private const string MainAdminEmail = "admin@schedlex.local";

    public async Task<DemoDataResetResultDto> ResetAsync(int? currentAdminUserId)
    {
        var preservedAdmin = await ResolvePreservedAdminAsync(currentAdminUserId);
        var result = await ResetCoreAsync(preservedAdmin);
        await dbContext.SaveChangesAsync();
        return result;
    }

    public async Task<DemoDataResetResultDto> ResetAndSeedAsync(int? currentAdminUserId)
    {
        var preservedAdmin = await ResolvePreservedAdminAsync(currentAdminUserId);
        var result = await ResetCoreAsync(preservedAdmin);

        var participants = new List<Participant>
        {
            new() { FullName = "Judge Test", Role = ParticipantRole.Judge },
            new() { FullName = "Prosecutor Test", Role = ParticipantRole.Prosecutor },
            new() { FullName = "Defender One", Role = ParticipantRole.Defender },
            new() { FullName = "Defender Two", Role = ParticipantRole.Defender },
            new() { FullName = "Defender Three", Role = ParticipantRole.Defender }
        };

        dbContext.Participants.AddRange(participants);
        await dbContext.SaveChangesAsync();

        var users = new List<AppUser>
        {
            new()
            {
                FullName = "Judge Test",
                Email = "judge@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Judge,
                ParticipantId = participants[0].Id,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                FullName = "Prosecutor Test",
                Email = "prosecutor@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Prosecutor,
                ParticipantId = participants[1].Id,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                FullName = "Assistant Test",
                Email = "assistant@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Assistant,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                FullName = "Defender One",
                Email = "defender1@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Defender,
                ParticipantId = participants[2].Id,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                FullName = "Defender Two",
                Email = "defender2@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Defender,
                ParticipantId = participants[3].Id,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                FullName = "Defender Three",
                Email = "defender3@test.com",
                PasswordHash = passwordHasher.Hash("Test123!"),
                Role = UserRole.Defender,
                ParticipantId = participants[4].Id,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            }
        };

        dbContext.Users.AddRange(users);
        await dbContext.SaveChangesAsync();

        var courtrooms = new List<Courtroom>
        {
            new() { Name = "Room A", Capacity = 24 },
            new() { Name = "Room B", Capacity = 16 }
        };

        dbContext.Courtrooms.AddRange(courtrooms);
        await dbContext.SaveChangesAsync();

        var courtCase = new CourtCase
        {
            CaseNumber = "TEST-001",
            Title = "Scheduling Test Case",
            DurationMinutes = 60,
            Priority = CasePriority.Medium,
            JudgeId = participants[0].Id,
            ProsecutorId = participants[1].Id,
            DefenderId = participants[2].Id,
            CaseDefenders = new List<CaseDefender>
            {
                new() { DefenderId = participants[2].Id },
                new() { DefenderId = participants[3].Id },
                new() { DefenderId = participants[4].Id }
            }
        };

        dbContext.CourtCases.Add(courtCase);
        await dbContext.SaveChangesAsync();

        var userAvailabilityBlocks = new List<AvailabilityBlock>
        {
            CreateAvailabilityBlock(users[0], participants[0].Id, new DateTime(2026, 4, 15, 10, 0, 0), new DateTime(2026, 4, 15, 11, 0, 0), "Judicial review"),
            CreateAvailabilityBlock(users[0], participants[0].Id, new DateTime(2026, 4, 16, 14, 0, 0), new DateTime(2026, 4, 16, 15, 0, 0), "Chambers meeting"),
            CreateAvailabilityBlock(users[1], participants[1].Id, new DateTime(2026, 4, 15, 9, 30, 0), new DateTime(2026, 4, 15, 10, 30, 0), "Witness prep"),
            CreateAvailabilityBlock(users[1], participants[1].Id, new DateTime(2026, 4, 16, 13, 0, 0), new DateTime(2026, 4, 16, 14, 0, 0), "Evidence review"),
            CreateAvailabilityBlock(users[3], participants[2].Id, new DateTime(2026, 4, 15, 11, 0, 0), new DateTime(2026, 4, 15, 12, 0, 0), "Client conference"),
            CreateAvailabilityBlock(users[3], participants[2].Id, new DateTime(2026, 4, 16, 15, 0, 0), new DateTime(2026, 4, 16, 16, 0, 0), "Case prep"),
            CreateAvailabilityBlock(users[4], participants[3].Id, new DateTime(2026, 4, 15, 9, 0, 0), new DateTime(2026, 4, 15, 9, 45, 0), "Document review"),
            CreateAvailabilityBlock(users[4], participants[3].Id, new DateTime(2026, 4, 16, 12, 0, 0), new DateTime(2026, 4, 16, 13, 0, 0), "Strategy call"),
            CreateAvailabilityBlock(users[5], participants[4].Id, new DateTime(2026, 4, 15, 16, 0, 0), new DateTime(2026, 4, 15, 17, 0, 0), "Client visit"),
            CreateAvailabilityBlock(users[5], participants[4].Id, new DateTime(2026, 4, 16, 10, 0, 0), new DateTime(2026, 4, 16, 11, 0, 0), "Motion drafting")
        };

        var courtroomAvailabilityBlocks = new List<CourtroomAvailability>
        {
            new() { CourtroomId = courtrooms[0].Id, StartTime = new DateTime(2026, 4, 15, 9, 0, 0), EndTime = new DateTime(2026, 4, 15, 10, 30, 0), Reason = "Maintenance" },
            new() { CourtroomId = courtrooms[0].Id, StartTime = new DateTime(2026, 4, 16, 13, 0, 0), EndTime = new DateTime(2026, 4, 16, 14, 0, 0), Reason = "Reserved setup" },
            new() { CourtroomId = courtrooms[1].Id, StartTime = new DateTime(2026, 4, 15, 11, 0, 0), EndTime = new DateTime(2026, 4, 15, 12, 0, 0), Reason = "Audio testing" },
            new() { CourtroomId = courtrooms[1].Id, StartTime = new DateTime(2026, 4, 16, 15, 0, 0), EndTime = new DateTime(2026, 4, 16, 16, 30, 0), Reason = "Interpreter setup" }
        };

        dbContext.AvailabilityBlocks.AddRange(userAvailabilityBlocks);
        dbContext.CourtroomAvailabilities.AddRange(courtroomAvailabilityBlocks);

        result.SeededUsers = users.Count;
        result.SeededParticipants = participants.Count;
        result.SeededCourtrooms = courtrooms.Count;
        result.SeededCourtCases = 1;
        result.SeededAvailabilityBlocks = userAvailabilityBlocks.Count;
        result.SeededCourtroomAvailabilityBlocks = courtroomAvailabilityBlocks.Count;

        await dbContext.SaveChangesAsync();
        return result;
    }

    private async Task<AppUser> ResolvePreservedAdminAsync(int? currentAdminUserId)
    {
        var preservedAdmin = await dbContext.Users
            .Where(x => x.Email == MainAdminEmail && x.Role == UserRole.Admin)
            .FirstOrDefaultAsync();

        if (preservedAdmin is null && currentAdminUserId.HasValue)
        {
            preservedAdmin = await dbContext.Users
                .FirstOrDefaultAsync(x => x.Id == currentAdminUserId.Value && x.Role == UserRole.Admin);
        }

        if (preservedAdmin is null)
        {
            throw new InvalidOperationException("A main admin account could not be found. Reset was cancelled for safety.");
        }

        return preservedAdmin;
    }

    private async Task<DemoDataResetResultDto> ResetCoreAsync(AppUser preservedAdmin)
    {
        var result = new DemoDataResetResultDto
        {
            RemovedHearings = await dbContext.Hearings.CountAsync(),
            RemovedAvailabilityBlocks = await dbContext.AvailabilityBlocks.CountAsync(),
            RemovedCourtroomAvailabilityBlocks = await dbContext.CourtroomAvailabilities.CountAsync(),
            RemovedCaseDefenders = await dbContext.CaseDefenders.CountAsync(),
            RemovedCourtCases = await dbContext.CourtCases.CountAsync(),
            RemovedCourtrooms = await dbContext.Courtrooms.CountAsync(),
            RemovedParticipants = await dbContext.Participants.CountAsync(),
            RemovedUsers = await dbContext.Users.CountAsync(x => x.Id != preservedAdmin.Id),
            PreservedAdminUserId = preservedAdmin.Id,
            PreservedAdminEmail = preservedAdmin.Email
        };

        var hearings = await dbContext.Hearings.ToListAsync();
        var availabilityBlocks = await dbContext.AvailabilityBlocks.ToListAsync();
        var courtroomAvailabilityBlocks = await dbContext.CourtroomAvailabilities.ToListAsync();
        var caseDefenders = await dbContext.CaseDefenders.ToListAsync();
        var courtCases = await dbContext.CourtCases.ToListAsync();
        var courtrooms = await dbContext.Courtrooms.ToListAsync();
        var users = await dbContext.Users.Where(x => x.Id != preservedAdmin.Id).ToListAsync();
        var participants = await dbContext.Participants.ToListAsync();

        dbContext.Hearings.RemoveRange(hearings);
        dbContext.AvailabilityBlocks.RemoveRange(availabilityBlocks);
        dbContext.CourtroomAvailabilities.RemoveRange(courtroomAvailabilityBlocks);
        dbContext.CaseDefenders.RemoveRange(caseDefenders);
        dbContext.CourtCases.RemoveRange(courtCases);
        dbContext.Courtrooms.RemoveRange(courtrooms);
        dbContext.Users.RemoveRange(users);
        dbContext.Participants.RemoveRange(participants);

        preservedAdmin.ParticipantId = null;
        preservedAdmin.IsActive = true;
        preservedAdmin.MustChangePassword = false;
        return result;
    }

    private static AvailabilityBlock CreateAvailabilityBlock(AppUser user, int participantId, DateTime startTime, DateTime endTime, string reason)
    {
        return new AvailabilityBlock
        {
            UserId = user.Id,
            ParticipantId = participantId,
            StartTime = startTime,
            EndTime = endTime,
            Reason = reason
        };
    }
}
