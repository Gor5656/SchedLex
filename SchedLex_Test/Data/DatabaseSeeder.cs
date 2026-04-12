using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Models;

namespace SchedLex_Test.Data;

public interface IDatabaseSeeder
{
    Task SeedAsync();
}

public class DatabaseSeeder(AppDbContext dbContext, Services.IPasswordHasher passwordHasher) : IDatabaseSeeder
{
    public async Task SeedAsync()
    {
        var hasUsers = await dbContext.Users.AnyAsync();
        var hasParticipants = await dbContext.Participants.AnyAsync();
        var hasCourtrooms = await dbContext.Courtrooms.AnyAsync();
        var hasCases = await dbContext.CourtCases.AnyAsync();

        if (hasParticipants)
        {
            await EnsureCoreUsersAsync();
            await EnsureDefenderUsersAsync();
            return;
        }

        if (hasUsers || hasCourtrooms || hasCases)
        {
            await EnsureMainAdminAsync();
            return;
        }

        var participants = new List<Participant>
        {
            new() { FullName = "Judge Elena Markham", Role = ParticipantRole.Judge },
            new() { FullName = "Judge Robert Hale", Role = ParticipantRole.Judge },
            new() { FullName = "Prosecutor Nina Brooks", Role = ParticipantRole.Prosecutor },
            new() { FullName = "Prosecutor Daniel Price", Role = ParticipantRole.Prosecutor },
            new() { FullName = "Defender Ava Collins", Role = ParticipantRole.Defender },
            new() { FullName = "Defender Michael Reed", Role = ParticipantRole.Defender }
        };

        dbContext.Participants.AddRange(participants);
        await dbContext.SaveChangesAsync();
        await EnsureCoreUsersAsync();
        await EnsureDefenderUsersAsync();

        var courtrooms = new List<Courtroom>
        {
            new() { Name = "Courtroom A", Capacity = 30 },
            new() { Name = "Courtroom B", Capacity = 18 }
        };

        dbContext.Courtrooms.AddRange(courtrooms);
        await dbContext.SaveChangesAsync();

        var cases = new List<CourtCase>
        {
            new()
            {
                CaseNumber = "2026-CR-001",
                Title = "State v. Jordan Miles",
                DurationMinutes = 90,
                Priority = CasePriority.High,
                JudgeId = participants[0].Id,
                ProsecutorId = participants[2].Id,
                DefenderId = participants[4].Id,
                CaseDefenders = new List<CaseDefender>
                {
                    new() { DefenderId = participants[4].Id },
                    new() { DefenderId = participants[5].Id }
                }
            },
            new()
            {
                CaseNumber = "2026-CR-002",
                Title = "State v. Priya Bennett",
                DurationMinutes = 60,
                Priority = CasePriority.Medium,
                JudgeId = participants[1].Id,
                ProsecutorId = participants[3].Id,
                DefenderId = participants[5].Id,
                CaseDefenders = new List<CaseDefender>
                {
                    new() { DefenderId = participants[5].Id }
                }
            },
            new()
            {
                CaseNumber = "2026-CV-003",
                Title = "City Authority v. Harbor Transit",
                DurationMinutes = 120,
                Priority = CasePriority.Low,
                JudgeId = participants[0].Id,
                ProsecutorId = participants[3].Id,
                DefenderId = participants[5].Id,
                CaseDefenders = new List<CaseDefender>
                {
                    new() { DefenderId = participants[4].Id },
                    new() { DefenderId = participants[5].Id }
                }
            }
        };

        dbContext.CourtCases.AddRange(cases);
        await dbContext.SaveChangesAsync();

        var availabilityBlocks = new List<AvailabilityBlock>
        {
            new() { ParticipantId = participants[0].Id, StartTime = new DateTime(2026, 4, 6, 9, 0, 0), EndTime = new DateTime(2026, 4, 6, 10, 30, 0), Reason = "Judicial conference" },
            new() { ParticipantId = participants[0].Id, StartTime = new DateTime(2026, 4, 7, 13, 0, 0), EndTime = new DateTime(2026, 4, 7, 15, 0, 0), Reason = "Chambers review" },
            new() { ParticipantId = participants[1].Id, StartTime = new DateTime(2026, 4, 6, 11, 0, 0), EndTime = new DateTime(2026, 4, 6, 12, 0, 0), Reason = "Administrative hearing" },
            new() { ParticipantId = participants[2].Id, StartTime = new DateTime(2026, 4, 6, 10, 0, 0), EndTime = new DateTime(2026, 4, 6, 11, 30, 0), Reason = "Witness prep" },
            new() { ParticipantId = participants[3].Id, StartTime = new DateTime(2026, 4, 8, 14, 0, 0), EndTime = new DateTime(2026, 4, 8, 16, 0, 0), Reason = "Case review" },
            new() { ParticipantId = participants[4].Id, StartTime = new DateTime(2026, 4, 6, 8, 30, 0), EndTime = new DateTime(2026, 4, 6, 9, 30, 0), Reason = "Client meeting" },
            new() { ParticipantId = participants[5].Id, StartTime = new DateTime(2026, 4, 7, 9, 0, 0), EndTime = new DateTime(2026, 4, 7, 10, 30, 0), Reason = "Motion drafting" }
        };

        dbContext.AvailabilityBlocks.AddRange(availabilityBlocks);

        var courtroomAvailability = new List<CourtroomAvailability>
        {
            new() { CourtroomId = courtrooms[0].Id, StartTime = new DateTime(2026, 4, 6, 9, 0, 0), EndTime = new DateTime(2026, 4, 6, 10, 0, 0), Reason = "Maintenance" },
            new() { CourtroomId = courtrooms[1].Id, StartTime = new DateTime(2026, 4, 8, 11, 0, 0), EndTime = new DateTime(2026, 4, 8, 12, 30, 0), Reason = "Reserved for jury orientation" }
        };

        dbContext.CourtroomAvailabilities.AddRange(courtroomAvailability);

        var hearings = new List<Hearing>
        {
            new()
            {
                CaseId = cases[1].Id,
                CourtroomId = courtrooms[0].Id,
                StartTime = new DateTime(2026, 4, 6, 13, 0, 0),
                EndTime = new DateTime(2026, 4, 6, 14, 0, 0),
                Status = HearingStatus.Scheduled
            },
            new()
            {
                CaseId = cases[2].Id,
                CourtroomId = courtrooms[1].Id,
                StartTime = new DateTime(2026, 4, 7, 11, 0, 0),
                EndTime = new DateTime(2026, 4, 7, 13, 0, 0),
                Status = HearingStatus.Scheduled
            }
        };

        dbContext.Hearings.AddRange(hearings);
        await dbContext.SaveChangesAsync();
    }

    private async Task EnsureMainAdminAsync()
    {
        var admin = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == "admin@schedlex.local");
        if (admin is null)
        {
            dbContext.Users.Add(new AppUser
            {
                FullName = "Admin User",
                Email = "admin@schedlex.local",
                PasswordHash = passwordHasher.Hash("Admin123!"),
                Role = UserRole.Admin,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            admin.FullName = "Admin User";
            admin.Role = UserRole.Admin;
            admin.IsActive = true;
            admin.MustChangePassword = false;
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task EnsureCoreUsersAsync()
    {
        var judgeParticipantId = await dbContext.Participants
            .Where(x => x.Role == ParticipantRole.Judge && x.FullName.Contains("Elena"))
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();
        var prosecutorParticipantId = await dbContext.Participants
            .Where(x => x.Role == ParticipantRole.Prosecutor && x.FullName.Contains("Nina"))
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();

        var seededAccounts = new[]
        {
            new { FullName = "Admin User", Email = "admin@schedlex.local", Password = "Admin123!", Role = UserRole.Admin, ParticipantId = (int?)null },
            new { FullName = "Judge Demo", Email = "judge@schedlex.local", Password = "Judge123!", Role = UserRole.Judge, ParticipantId = judgeParticipantId },
            new { FullName = "Assistant Demo", Email = "assistant@schedlex.local", Password = "Assistant123!", Role = UserRole.Assistant, ParticipantId = (int?)null },
            new { FullName = "Prosecutor Nina Brooks", Email = "prosecutor.nina@schedlex.local", Password = "Prosecutor123!", Role = UserRole.Prosecutor, ParticipantId = prosecutorParticipantId }
        };

        foreach (var account in seededAccounts)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == account.Email);
            if (user is null)
            {
                dbContext.Users.Add(new AppUser
                {
                    FullName = account.FullName,
                    Email = account.Email,
                    PasswordHash = passwordHasher.Hash(account.Password),
                    Role = account.Role,
                    ParticipantId = account.ParticipantId,
                    IsActive = true,
                    MustChangePassword = false,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                user.FullName = account.FullName;
                user.Role = account.Role;
                user.ParticipantId = account.ParticipantId;
                user.PasswordHash = passwordHasher.Hash(account.Password);
                user.IsActive = true;
                user.MustChangePassword = false;
            }
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task EnsureDefenderUsersAsync()
    {
        var defenders = await dbContext.Participants
            .Where(x => x.Role == ParticipantRole.Defender)
            .OrderBy(x => x.FullName)
            .ToListAsync();

        var seededAccounts = new[]
        {
            new { Email = "defender.ava@schedlex.local", Password = "Defender2026!", Defender = defenders.FirstOrDefault(x => x.FullName.Contains("Ava")) },
            new { Email = "defender.michael@schedlex.local", Password = "Defender2026!", Defender = defenders.FirstOrDefault(x => x.FullName.Contains("Michael")) }
        };

        foreach (var account in seededAccounts.Where(x => x.Defender is not null))
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == account.Email);
            if (user is null)
            {
                dbContext.Users.Add(new AppUser
                {
                    FullName = account.Defender!.FullName,
                    Email = account.Email,
                    PasswordHash = passwordHasher.Hash(account.Password),
                    Role = UserRole.Defender,
                    ParticipantId = account.Defender.Id,
                    IsActive = true,
                    MustChangePassword = false,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                user.FullName = account.Defender!.FullName;
                user.Role = UserRole.Defender;
                user.ParticipantId = account.Defender!.Id;
                user.PasswordHash = passwordHasher.Hash(account.Password);
                user.IsActive = true;
                user.MustChangePassword = false;
            }
        }

        await dbContext.SaveChangesAsync();
    }
}
