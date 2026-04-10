using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.DTOs.Scheduling;
using SchedLex_Test.Models;

namespace SchedLex_Test.Services;

public class SchedulingService(AppDbContext dbContext, IUserContext userContext) : ISchedulingService
{
    private static readonly TimeSpan DayStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan DayEnd = TimeSpan.FromHours(17);
    private static readonly TimeSpan ScanStep = TimeSpan.FromMinutes(30);
    private const int MaxSlotsToReturn = 8;

    public async Task<IReadOnlyList<AvailableSlotDto>> FindAvailableSlotsAsync(FindSlotsRequestDto request)
    {
        var courtCase = await LoadCaseAsync(request.CaseId);
        if (courtCase is null)
        {
            return [];
        }

        var rangeStart = request.FromDate.Date.Add(DayStart);
        var rangeEnd = request.ToDate.Date.Add(DayEnd);
        if (rangeEnd <= rangeStart)
        {
            return [];
        }

        var participantIds = GetCaseParticipantIds(courtCase);

        var participantBusy = await dbContext.AvailabilityBlocks
            .Where(x => participantIds.Contains(x.ParticipantId) && x.StartTime < rangeEnd && x.EndTime > rangeStart)
            .ToListAsync();

        var scheduledHearings = await dbContext.Hearings
            .Include(h => h.Case)
            .ThenInclude(c => c!.CaseDefenders)
            .Where(h => h.Status != HearingStatus.Cancelled && h.Status != HearingStatus.Rejected && h.StartTime < rangeEnd && h.EndTime > rangeStart)
            .ToListAsync();

        var courtroomBusy = await dbContext.CourtroomAvailabilities
            .Where(x => x.StartTime < rangeEnd && x.EndTime > rangeStart)
            .ToListAsync();

        var courtrooms = await dbContext.Courtrooms
            .OrderBy(x => x.Name)
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();
        var duration = TimeSpan.FromMinutes(courtCase.DurationMinutes);

        for (var current = rangeStart; current.Add(duration) <= rangeEnd; current = current.Add(ScanStep))
        {
            if (current.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var slotEnd = current.Add(duration);
            if (current.TimeOfDay < DayStart || slotEnd.TimeOfDay > DayEnd)
            {
                continue;
            }

            if (participantBusy.Any(block => Overlaps(current, slotEnd, block.StartTime, block.EndTime)))
            {
                continue;
            }

            var participantHearingConflict = scheduledHearings.Any(h =>
                h.Case is not null &&
                CasesShareParticipants(h.Case, participantIds) &&
                Overlaps(current, slotEnd, h.StartTime, h.EndTime));

            if (participantHearingConflict)
            {
                continue;
            }

            foreach (var courtroom in courtrooms)
            {
                var courtroomConflict = scheduledHearings.Any(h =>
                    h.CourtroomId == courtroom.Id &&
                    Overlaps(current, slotEnd, h.StartTime, h.EndTime));

                var courtroomUnavailable = courtroomBusy.Any(x =>
                    x.CourtroomId == courtroom.Id &&
                    Overlaps(current, slotEnd, x.StartTime, x.EndTime));

                if (courtroomConflict || courtroomUnavailable)
                {
                    continue;
                }

                slots.Add(new AvailableSlotDto
                {
                    CourtroomId = courtroom.Id,
                    CourtroomName = courtroom.Name,
                    StartTime = current,
                    EndTime = slotEnd
                });

                break;
            }

            if (slots.Count >= MaxSlotsToReturn)
            {
                break;
            }
        }

        return slots;
    }

    public async Task<SchedulingResultDto> ScheduleHearingAsync(ScheduleHearingRequestDto request)
    {
        var courtCase = await LoadCaseAsync(request.CaseId);
        if (courtCase is null)
        {
            return new SchedulingResultDto { Success = false, Message = "Court case was not found." };
        }

        var courtroomExists = await dbContext.Courtrooms.AnyAsync(x => x.Id == request.CourtroomId);
        if (!courtroomExists)
        {
            return new SchedulingResultDto { Success = false, Message = "Courtroom was not found." };
        }

        var endTime = request.StartTime.AddMinutes(courtCase.DurationMinutes);
        var isValid = await ValidateSlotAsync(request.CaseId, request.CourtroomId, request.StartTime, endTime);
        if (!isValid && !(request.OverrideConflicts && userContext.IsAdmin))
        {
            return new SchedulingResultDto { Success = false, Message = "The selected slot is no longer available." };
        }

        var hearing = new Hearing
        {
            CaseId = request.CaseId,
            CourtroomId = request.CourtroomId,
            StartTime = request.StartTime,
            EndTime = endTime,
            Status = userContext.IsAdmin ? HearingStatus.Approved : HearingStatus.PendingReview,
            ScheduledByUserId = userContext.UserId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Hearings.Add(hearing);
        await dbContext.SaveChangesAsync();

        var saved = await dbContext.Hearings
            .Include(h => h.Case)
            .Include(h => h.Courtroom)
            .Include(h => h.ScheduledByUser)
            .Include(h => h.ReviewedByUser)
            .FirstAsync(h => h.Id == hearing.Id);

        return new SchedulingResultDto
        {
            Success = true,
            Message = "Hearing scheduled successfully.",
            Hearing = MapHearingDto(saved)
        };
    }

    public async Task<bool> ValidateSlotAsync(int caseId, int courtroomId, DateTime startTime, DateTime endTime)
    {
        var courtCase = await LoadCaseAsync(caseId);
        if (courtCase is null)
        {
            return false;
        }

        if (startTime.TimeOfDay < DayStart || endTime.TimeOfDay > DayEnd)
        {
            return false;
        }

        if (startTime.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        var participantIds = GetCaseParticipantIds(courtCase);

        var busyBlockConflict = await dbContext.AvailabilityBlocks.AnyAsync(x =>
            participantIds.Contains(x.ParticipantId) &&
            startTime < x.EndTime &&
            endTime > x.StartTime);

        if (busyBlockConflict)
        {
            return false;
        }

        var hearings = await dbContext.Hearings
            .Include(h => h.Case)
            .ThenInclude(c => c!.CaseDefenders)
            .Where(h => h.Status != HearingStatus.Cancelled && h.Status != HearingStatus.Rejected && h.StartTime < endTime && h.EndTime > startTime)
            .ToListAsync();

        var participantHearingConflict = hearings.Any(h =>
            h.Case is not null &&
            CasesShareParticipants(h.Case, participantIds));

        if (participantHearingConflict)
        {
            return false;
        }

        var courtroomConflict = hearings.Any(h => h.CourtroomId == courtroomId);
        if (courtroomConflict)
        {
            return false;
        }

        var courtroomUnavailable = await dbContext.CourtroomAvailabilities.AnyAsync(x =>
            x.CourtroomId == courtroomId &&
            startTime < x.EndTime &&
            endTime > x.StartTime);

        if (courtroomUnavailable)
        {
            return false;
        }

        return !courtroomConflict;
    }

    public HearingDto MapHearingDto(Hearing hearing)
    {
        return new HearingDto
        {
            Id = hearing.Id,
            CaseId = hearing.CaseId,
            CourtroomId = hearing.CourtroomId,
            StartTime = hearing.StartTime,
            EndTime = hearing.EndTime,
            Status = hearing.Status,
            CaseTitle = hearing.Case?.Title ?? string.Empty,
            CaseNumber = hearing.Case?.CaseNumber ?? string.Empty,
            CourtroomName = hearing.Courtroom?.Name ?? string.Empty,
            ScheduledByUserId = hearing.ScheduledByUserId,
            ScheduledByUserName = hearing.ScheduledByUser?.FullName ?? string.Empty,
            ReviewedByUserId = hearing.ReviewedByUserId,
            ReviewedByUserName = hearing.ReviewedByUser?.FullName ?? string.Empty,
            ReviewNotes = hearing.ReviewNotes,
            CreatedAt = hearing.CreatedAt,
            ReviewedAt = hearing.ReviewedAt
        };
    }

    private async Task<CourtCase?> LoadCaseAsync(int caseId)
    {
        return await dbContext.CourtCases
            .Include(c => c.Judge)
            .Include(c => c.Prosecutor)
            .Include(c => c.CaseDefenders)
            .FirstOrDefaultAsync(c => c.Id == caseId);
    }

    private static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        => startA < endB && endA > startB;

    private static int[] GetCaseParticipantIds(CourtCase courtCase)
    {
        return courtCase.CaseDefenders
            .Select(x => x.DefenderId)
            .Append(courtCase.JudgeId)
            .Append(courtCase.ProsecutorId)
            .Distinct()
            .ToArray();
    }

    private static bool CasesShareParticipants(CourtCase courtCase, IReadOnlyCollection<int> participantIds)
    {
        if (participantIds.Contains(courtCase.JudgeId) || participantIds.Contains(courtCase.ProsecutorId))
        {
            return true;
        }

        return courtCase.CaseDefenders.Any(x => participantIds.Contains(x.DefenderId));
    }
}
