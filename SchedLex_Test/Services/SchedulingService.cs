using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.DTOs.Scheduling;
using SchedLex_Test.Models;

namespace SchedLex_Test.Services;

public class SchedulingService(AppDbContext dbContext, IUserContext userContext) : ISchedulingService
{
    private static readonly TimeSpan DayStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan DayEnd = TimeSpan.FromHours(18);
    private static readonly TimeSpan ScanStep = TimeSpan.FromMinutes(30);
    private const int MaxSlotsToReturn = 8;
    private const int SuggestedSlotsToReturn = 5;
    private const int SuggestionSearchDays = 14;

    public async Task<FindSlotsResponseDto> FindAvailableSlotsAsync(FindSlotsRequestDto request)
    {
        var courtCase = await LoadCaseAsync(request.CaseId);
        if (courtCase is null)
        {
            return new FindSlotsResponseDto();
        }

        var rangeStart = request.FromDate.Date.Add(DayStart);
        var rangeEnd = request.ToDate.Date.Add(DayEnd);
        if (rangeEnd <= rangeStart)
        {
            return new FindSlotsResponseDto();
        }

        var duration = TimeSpan.FromMinutes(courtCase.DurationMinutes);
        var slots = await FindSlotsInRangeAsync(courtCase, rangeStart, rangeEnd, duration, MaxSlotsToReturn);

        if (slots.Count > 0)
        {
            return new FindSlotsResponseDto { Slots = slots };
        }

        var suggestionStart = request.ToDate.Date.AddDays(1).Add(DayStart);
        var suggestionEnd = request.ToDate.Date.AddDays(SuggestionSearchDays).Add(DayEnd);
        var suggestedSlots = await FindSlotsInRangeAsync(courtCase, suggestionStart, suggestionEnd, duration, SuggestedSlotsToReturn);

        return new FindSlotsResponseDto
        {
            Slots = [],
            Message = "No available slots in selected range",
            SuggestedSlots = suggestedSlots
        };
    }

    public async Task<SchedulingResultDto> ScheduleHearingAsync(ScheduleHearingRequestDto request)
    {
        var courtCase = await LoadCaseAsync(request.CaseId);
        if (courtCase is null)
        {
            return new SchedulingResultDto { Success = false, Message = "Court case was not found." };
        }

        if (userContext.Role is not nameof(UserRole.Assistant) and not nameof(UserRole.Judge))
        {
            return new SchedulingResultDto { Success = false, Message = "Only Assistant and Judge can schedule hearings." };
        }

        if (userContext.Role == nameof(UserRole.Judge) && userContext.ParticipantId != courtCase.JudgeId)
        {
            return new SchedulingResultDto { Success = false, Message = "Judge can schedule only hearings assigned to them." };
        }

        var courtroomExists = await dbContext.Courtrooms.AnyAsync(x => x.Id == request.CourtroomId);
        if (!courtroomExists)
        {
            return new SchedulingResultDto { Success = false, Message = "Courtroom was not found." };
        }

        var endTime = request.StartTime.AddMinutes(courtCase.DurationMinutes);
        var isValid = await ValidateSlotAsync(request.CaseId, request.CourtroomId, request.StartTime, endTime);
        if (!isValid)
        {
            return new SchedulingResultDto { Success = false, Message = "The selected slot is no longer available." };
        }

        var hearing = new Hearing
        {
            CaseId = request.CaseId,
            CourtroomId = request.CourtroomId,
            StartTime = request.StartTime,
            EndTime = endTime,
            Status = userContext.Role == nameof(UserRole.Judge) ? HearingStatus.Approved : HearingStatus.PendingReview,
            ScheduledByUserId = userContext.UserId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Hearings.Add(hearing);
        await dbContext.SaveChangesAsync();

        if (hearing.Status == HearingStatus.Approved)
        {
            await EnsureConfirmedHearingBlocksAsync(hearing.Id);
        }

        var saved = await dbContext.Hearings
            .Include(h => h.Case)
            .ThenInclude(c => c!.CaseDefenders)
            .Include(h => h.Courtroom)
            .Include(h => h.ScheduledByUser)
            .Include(h => h.ReviewedByUser)
            .FirstAsync(h => h.Id == hearing.Id);

        return new SchedulingResultDto
        {
            Success = true,
            Message = hearing.Status == HearingStatus.Approved
                ? "Hearing scheduled and confirmed."
                : "Hearing scheduled and is pending judge confirmation.",
            Hearing = MapHearingDto(saved)
        };
    }

    public async Task<SchedulingResultDto> ConfirmHearingAsync(int hearingId)
    {
        var hearing = await dbContext.Hearings
            .Include(h => h.Case)
            .ThenInclude(c => c!.CaseDefenders)
            .Include(h => h.Courtroom)
            .Include(h => h.ScheduledByUser)
            .Include(h => h.ReviewedByUser)
            .FirstOrDefaultAsync(h => h.Id == hearingId);

        if (hearing is null || hearing.Case is null)
        {
            return new SchedulingResultDto { Success = false, Message = "Hearing was not found." };
        }

        if (!CanCurrentUserManageConfirmation(hearing))
        {
            return new SchedulingResultDto { Success = false, Message = "You are not allowed to confirm this hearing." };
        }

        var wasAlreadyApproved = hearing.Status == HearingStatus.Approved;
        hearing.Status = HearingStatus.Approved;
        hearing.ReviewedByUserId = userContext.UserId;
        hearing.ReviewedAt = DateTime.UtcNow;

        await EnsureConfirmationBlocksAsync(hearing);
        await dbContext.SaveChangesAsync();

        return new SchedulingResultDto
        {
            Success = true,
            Message = wasAlreadyApproved ? "Hearing already confirmed." : "Hearing confirmed.",
            Hearing = MapHearingDto(hearing)
        };
    }

    public async Task EnsureConfirmedHearingBlocksAsync(int hearingId)
    {
        var hearing = await dbContext.Hearings
            .Include(h => h.Case)
            .ThenInclude(c => c!.CaseDefenders)
            .Include(h => h.Courtroom)
            .FirstOrDefaultAsync(h => h.Id == hearingId);

        if (hearing is null || hearing.Case is null || hearing.Status != HearingStatus.Approved)
        {
            return;
        }

        await EnsureConfirmationBlocksAsync(hearing);
        await dbContext.SaveChangesAsync();
    }

    public async Task<bool> ValidateSlotAsync(int caseId, int courtroomId, DateTime startTime, DateTime endTime)
    {
        var courtCase = await LoadCaseAsync(caseId);
        if (courtCase is null)
        {
            return false;
        }

        if (!IsWithinWorkingHours(startTime, endTime))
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

    private async Task<IReadOnlyList<AvailableSlotDto>> FindSlotsInRangeAsync(
        CourtCase courtCase,
        DateTime rangeStart,
        DateTime rangeEnd,
        TimeSpan duration,
        int maxSlots)
    {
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

        for (var current = rangeStart; current < rangeEnd; current = current.Add(ScanStep))
        {
            if (current.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            var slotEnd = current.Add(duration);
            if (slotEnd > rangeEnd || !IsWithinWorkingHours(current, slotEnd))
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

            if (slots.Count >= maxSlots)
            {
                break;
            }
        }

        return slots;
    }

    public HearingDto MapHearingDto(Hearing hearing)
    {
        return new HearingDto
        {
            Id = hearing.Id,
            CanConfirm = CanCurrentUserManageConfirmation(hearing) && hearing.Status != HearingStatus.Approved,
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

    private static bool IsWithinWorkingHours(DateTime startTime, DateTime endTime)
        => startTime.Date == endTime.Date &&
           startTime.TimeOfDay >= DayStart &&
           endTime.TimeOfDay <= DayEnd &&
           endTime > startTime;

    private bool CanCurrentUserManageConfirmation(Hearing hearing)
    {
        if (hearing.Case is null)
        {
            return false;
        }

        return userContext.Role == UserRole.Judge.ToString() &&
               userContext.ParticipantId == hearing.Case.JudgeId;
    }

    private async Task EnsureConfirmationBlocksAsync(Hearing hearing)
    {
        if (hearing.Case is null)
        {
            return;
        }

        var participantIds = GetCaseParticipantIds(hearing.Case);
        var usersByParticipantId = await dbContext.Users
            .Where(x => x.ParticipantId.HasValue && participantIds.Contains(x.ParticipantId.Value))
            .OrderBy(x => x.Id)
            .ToListAsync();

        var reason = $"Confirmed hearing #{hearing.Id}";

        foreach (var participantId in participantIds)
        {
            var user = usersByParticipantId.FirstOrDefault(x => x.ParticipantId == participantId);
            if (user is null)
            {
                continue;
            }

            var exists = await dbContext.AvailabilityBlocks.AnyAsync(x =>
                x.UserId == user.Id &&
                x.ParticipantId == participantId &&
                x.StartTime == hearing.StartTime &&
                x.EndTime == hearing.EndTime &&
                x.Reason == reason);

            if (exists)
            {
                continue;
            }

            dbContext.AvailabilityBlocks.Add(new AvailabilityBlock
            {
                UserId = user.Id,
                ParticipantId = participantId,
                StartTime = hearing.StartTime,
                EndTime = hearing.EndTime,
                Reason = reason
            });
        }

        var courtroomBlockExists = await dbContext.CourtroomAvailabilities.AnyAsync(x =>
            x.CourtroomId == hearing.CourtroomId &&
            x.StartTime == hearing.StartTime &&
            x.EndTime == hearing.EndTime &&
            x.Reason == reason);

        if (!courtroomBlockExists)
        {
            dbContext.CourtroomAvailabilities.Add(new CourtroomAvailability
            {
                CourtroomId = hearing.CourtroomId,
                StartTime = hearing.StartTime,
                EndTime = hearing.EndTime,
                Reason = reason
            });
        }
    }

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
