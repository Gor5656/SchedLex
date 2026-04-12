using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.AvailabilityBlocks;
using SchedLex_Test.DTOs.Defender;
using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.Models;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/defender")]
[Authorize(Roles = "Defender")]
public class DefenderController(AppDbContext dbContext, IUserContext userContext, ISchedulingService schedulingService) : ControllerBase
{
    [HttpGet("hearings")]
    public async Task<ActionResult<IEnumerable<HearingDto>>> GetHearings()
    {
        var participantId = GetParticipantId();
        if (participantId is null)
        {
            return Forbid();
        }

        var hearings = await dbContext.Hearings
            .Include(x => x.Case)
            .ThenInclude(x => x!.CaseDefenders)
            .Include(x => x.Case)
            .ThenInclude(x => x!.Judge)
            .Include(x => x.Case)
            .ThenInclude(x => x!.Prosecutor)
            .Include(x => x.Courtroom)
            .Include(x => x.ScheduledByUser)
            .Include(x => x.ReviewedByUser)
            .Where(x => x.Case!.CaseDefenders.Any(defender => defender.DefenderId == participantId.Value))
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        return Ok(hearings.Select(schedulingService.MapHearingDto));
    }

    [HttpGet("availability")]
    public async Task<ActionResult<IEnumerable<AvailabilityBlockDto>>> GetAvailability()
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Forbid();
        }

        var blocks = await dbContext.AvailabilityBlocks
            .Where(x => x.UserId == currentUser.Id)
            .OrderBy(x => x.StartTime)
            .Select(x => new AvailabilityBlockDto
            {
                Id = x.Id,
                UserId = currentUser.Id,
                UserName = currentUser.FullName,
                UserRole = currentUser.Role.ToString(),
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Reason = x.Reason
            })
            .ToListAsync();

        return Ok(blocks);
    }

    [HttpPost("availability")]
    public async Task<ActionResult<AvailabilityBlockDto>> CreateAvailability(DefenderAvailabilityCreateUpdateDto dto)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser?.ParticipantId is null)
        {
            return Forbid();
        }

        var block = new AvailabilityBlock
        {
            UserId = currentUser.Id,
            ParticipantId = currentUser.ParticipantId.Value,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = dto.Reason.Trim()
        };

        dbContext.AvailabilityBlocks.Add(block);
        await dbContext.SaveChangesAsync();

        return Ok(MapAvailability(block, currentUser));
    }

    [HttpPut("availability/{id:int}")]
    public async Task<ActionResult<AvailabilityBlockDto>> UpdateAvailability(int id, DefenderAvailabilityCreateUpdateDto dto)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Forbid();
        }

        var block = await dbContext.AvailabilityBlocks
            .FirstOrDefaultAsync(x => x.Id == id);

        if (block is null)
        {
            return NotFound();
        }

        if (block.UserId != currentUser.Id)
        {
            return Forbid();
        }

        block.StartTime = dto.StartTime;
        block.EndTime = dto.EndTime;
        block.Reason = dto.Reason.Trim();
        await dbContext.SaveChangesAsync();

        return Ok(MapAvailability(block, currentUser));
    }

    [HttpDelete("availability/{id:int}")]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Forbid();
        }

        var block = await dbContext.AvailabilityBlocks
            .FirstOrDefaultAsync(x => x.Id == id);

        if (block is null)
        {
            return NotFound();
        }

        if (block.UserId != currentUser.Id)
        {
            return Forbid();
        }

        dbContext.AvailabilityBlocks.Remove(block);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    private int? GetParticipantId() => userContext.ParticipantId;

    private async Task<AppUser?> GetCurrentUserAsync()
    {
        return userContext.UserId is null
            ? null
            : await dbContext.Users.FirstOrDefaultAsync(x => x.Id == userContext.UserId.Value && x.IsActive);
    }

    private static AvailabilityBlockDto MapAvailability(AvailabilityBlock block, AppUser user)
    {
        return new AvailabilityBlockDto
        {
            Id = block.Id,
            UserId = user.Id,
            UserName = user.FullName,
            UserRole = user.Role.ToString(),
            StartTime = block.StartTime,
            EndTime = block.EndTime,
            Reason = block.Reason
        };
    }
}
