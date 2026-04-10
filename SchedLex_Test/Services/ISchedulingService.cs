using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.DTOs.Scheduling;

namespace SchedLex_Test.Services;

public interface ISchedulingService
{
    Task<IReadOnlyList<AvailableSlotDto>> FindAvailableSlotsAsync(FindSlotsRequestDto request);
    Task<SchedulingResultDto> ScheduleHearingAsync(ScheduleHearingRequestDto request);
    Task<bool> ValidateSlotAsync(int caseId, int courtroomId, DateTime startTime, DateTime endTime);
    HearingDto MapHearingDto(Models.Hearing hearing);
}
