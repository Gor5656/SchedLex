using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedLex_Test.DTOs.Scheduling;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Judge,Assistant")]
public class SchedulingController(ISchedulingService schedulingService) : ControllerBase
{
    [HttpPost("find-slots")]
    public async Task<ActionResult<FindSlotsResponseDto>> FindSlots(FindSlotsRequestDto request)
    {
        var result = await schedulingService.FindAvailableSlotsAsync(request);
        return Ok(result);
    }

    [HttpPost("schedule-hearing")]
    public async Task<ActionResult<SchedulingResultDto>> ScheduleHearing(ScheduleHearingRequestDto request)
    {
        var result = await schedulingService.ScheduleHearingAsync(request);
        if (!result.Success)
        {
            if (result.Message is "Only Assistant and Judge can schedule hearings." or "Judge can schedule only hearings assigned to them.")
            {
                return Forbid();
            }

            return Conflict(result);
        }

        return Ok(result);
    }
}
