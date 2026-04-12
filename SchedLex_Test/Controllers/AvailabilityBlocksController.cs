using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.AvailabilityBlocks;
using SchedLex_Test.Models;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AvailabilityBlocksController(AppDbContext dbContext, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AvailabilityBlockDto>>> GetAll()
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var blocks = await dbContext.AvailabilityBlocks
            .Where(x => x.UserId == currentUser.Id)
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        return Ok(blocks.Select(x => MapBlock(x, currentUser)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AvailabilityBlockDto>> GetById(int id)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var block = await dbContext.AvailabilityBlocks.FirstOrDefaultAsync(x => x.Id == id);

        if (block is null)
        {
            return NotFound();
        }

        if (block.UserId != currentUser.Id)
        {
            return Forbid();
        }

        return Ok(MapBlock(block, currentUser));
    }

    [HttpPost]
    public async Task<ActionResult<AvailabilityBlockDto>> Create(AvailabilityBlockCreateUpdateDto dto)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var participantId = await EnsureParticipantLinkAsync(currentUser);
        if (participantId is null)
        {
            return BadRequest(new { message = "Your account cannot manage availability because it has no participant profile." });
        }

        var block = new AvailabilityBlock
        {
            UserId = currentUser.Id,
            ParticipantId = participantId.Value,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = dto.Reason.Trim()
        };

        dbContext.AvailabilityBlocks.Add(block);
        await dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = block.Id }, MapBlock(block, currentUser));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AvailabilityBlockDto>> Update(int id, AvailabilityBlockCreateUpdateDto dto)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var block = await dbContext.AvailabilityBlocks.FirstOrDefaultAsync(x => x.Id == id);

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
        return Ok(MapBlock(block, currentUser));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is null)
        {
            return Unauthorized();
        }

        var block = await dbContext.AvailabilityBlocks.FindAsync(id);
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

    private async Task<AppUser?> GetCurrentUserAsync()
    {
        return userContext.UserId is null
            ? null
            : await dbContext.Users.FirstOrDefaultAsync(x => x.Id == userContext.UserId.Value && x.IsActive);
    }

    private async Task<int?> EnsureParticipantLinkAsync(AppUser user)
    {
        if (user.ParticipantId.HasValue)
        {
            return user.ParticipantId.Value;
        }

        var participantRole = user.Role switch
        {
            UserRole.Judge => ParticipantRole.Judge,
            UserRole.Defender => ParticipantRole.Defender,
            UserRole.Prosecutor => ParticipantRole.Prosecutor,
            _ => (ParticipantRole?)null
        };

        if (participantRole is null)
        {
            return null;
        }

        var participant = await dbContext.Participants
            .Where(x => x.Role == participantRole.Value && x.FullName == user.FullName)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        if (participant is null)
        {
            participant = new Participant
            {
                FullName = user.FullName,
                Role = participantRole.Value
            };

            dbContext.Participants.Add(participant);
            await dbContext.SaveChangesAsync();
        }

        user.ParticipantId = participant.Id;
        await dbContext.SaveChangesAsync();

        return participant.Id;
    }

    private static AvailabilityBlockDto MapBlock(AvailabilityBlock block, AppUser user)
    {
        return new AvailabilityBlockDto
        {
            Id = block.Id,
            UserId = user.Id,
            StartTime = block.StartTime,
            EndTime = block.EndTime,
            Reason = block.Reason,
            UserName = user.FullName,
            UserRole = user.Role.ToString()
        };
    }
}
