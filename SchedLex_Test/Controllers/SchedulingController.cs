using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedLex_Test.DTOs.Scheduling;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Judge,Assistant")]
public class SchedulingController(ISchedulingService schedulingService) : ControllerBase
{
    [HttpPost("find-slots")]
    public async Task<ActionResult<IEnumerable<AvailableSlotDto>>> FindSlots(FindSlotsRequestDto request)
    {
        var slots = await schedulingService.FindAvailableSlotsAsync(request);
        return Ok(slots);
    }

    [HttpPost("schedule-hearing")]
    public async Task<ActionResult<SchedulingResultDto>> ScheduleHearing(ScheduleHearingRequestDto request)
    {
        var result = await schedulingService.ScheduleHearingAsync(request);
        if (!result.Success)
        {
            return Conflict(result);
        }

        return Ok(result);
    }
}
