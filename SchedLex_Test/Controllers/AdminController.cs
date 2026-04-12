using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Admin;
using SchedLex_Test.Models;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    AppDbContext dbContext,
    ISchedulingService schedulingService,
    IUserContext userContext,
    IDemoDataResetService demoDataResetService) : ControllerBase
{
    [HttpGet("hearings")]
    public async Task<IActionResult> GetHearings([FromQuery] HearingStatus? status, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? userId)
    {
        var query = dbContext.Hearings
            .Include(x => x.Case)
            .Include(x => x.Courtroom)
            .Include(x => x.ScheduledByUser)
            .Include(x => x.ReviewedByUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.StartTime >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.StartTime <= toDate.Value);
        }

        if (userId.HasValue)
        {
            query = query.Where(x => x.ScheduledByUserId == userId.Value);
        }

        var hearings = await query.OrderBy(x => x.StartTime).ToListAsync();
        return Ok(hearings.Select(schedulingService.MapHearingDto));
    }

    [HttpPost("hearings/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        return Forbid();
    }

    [HttpPost("hearings/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var hearing = await dbContext.Hearings.FindAsync(id);
        if (hearing is null)
        {
            return NotFound();
        }

        hearing.Status = HearingStatus.Cancelled;
        hearing.ReviewedByUserId = userContext.UserId;
        hearing.ReviewedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Hearing cancelled." });
    }

    [HttpPost("reset-demo-data")]
    public async Task<ActionResult<DemoDataResetResultDto>> ResetDemoData()
    {
        var result = await demoDataResetService.ResetAsync(userContext.UserId);
        return Ok(result);
    }

    [HttpPost("reset-and-seed")]
    public async Task<ActionResult<DemoDataResetResultDto>> ResetAndSeed()
    {
        var result = await demoDataResetService.ResetAndSeedAsync(userContext.UserId);
        return Ok(result);
    }
}
