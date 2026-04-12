using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.DTOs.Scheduling;

namespace SchedLex_Test.Services;

public interface ISchedulingService
{
    Task<FindSlotsResponseDto> FindAvailableSlotsAsync(FindSlotsRequestDto request);
    Task<SchedulingResultDto> ScheduleHearingAsync(ScheduleHearingRequestDto request);
    Task<SchedulingResultDto> ConfirmHearingAsync(int hearingId);
    Task EnsureConfirmedHearingBlocksAsync(int hearingId);
    Task<bool> ValidateSlotAsync(int caseId, int courtroomId, DateTime startTime, DateTime endTime);
    HearingDto MapHearingDto(Models.Hearing hearing);
}
