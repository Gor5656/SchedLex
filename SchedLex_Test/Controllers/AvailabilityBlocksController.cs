using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.AvailabilityBlocks;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Judge,Assistant")]
public class AvailabilityBlocksController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AvailabilityBlockDto>>> GetAll()
    {
        var blocks = await dbContext.AvailabilityBlocks
            .Include(x => x.Participant)
            .OrderBy(x => x.StartTime)
            .Select(x => new AvailabilityBlockDto
            {
                Id = x.Id,
                ParticipantId = x.ParticipantId,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Reason = x.Reason,
                ParticipantName = x.Participant!.FullName,
                ParticipantRole = x.Participant.Role.ToString()
            })
            .ToListAsync();

        return Ok(blocks);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AvailabilityBlockDto>> GetById(int id)
    {
        var block = await dbContext.AvailabilityBlocks
            .Include(x => x.Participant)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (block is null)
        {
            return NotFound();
        }

        return Ok(MapBlock(block));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<AvailabilityBlockDto>> Create(AvailabilityBlockCreateUpdateDto dto)
    {
        var participant = await dbContext.Participants.FindAsync(dto.ParticipantId);
        if (participant is null)
        {
            return BadRequest(new { message = "Participant was not found." });
        }

        var block = new AvailabilityBlock
        {
            ParticipantId = dto.ParticipantId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = dto.Reason.Trim()
        };

        dbContext.AvailabilityBlocks.Add(block);
        await dbContext.SaveChangesAsync();

        block.Participant = participant;
        return CreatedAtAction(nameof(GetById), new { id = block.Id }, MapBlock(block));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<AvailabilityBlockDto>> Update(int id, AvailabilityBlockCreateUpdateDto dto)
    {
        var block = await dbContext.AvailabilityBlocks
            .Include(x => x.Participant)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (block is null)
        {
            return NotFound();
        }

        var participant = await dbContext.Participants.FindAsync(dto.ParticipantId);
        if (participant is null)
        {
            return BadRequest(new { message = "Participant was not found." });
        }

        block.ParticipantId = dto.ParticipantId;
        block.StartTime = dto.StartTime;
        block.EndTime = dto.EndTime;
        block.Reason = dto.Reason.Trim();
        block.Participant = participant;

        await dbContext.SaveChangesAsync();
        return Ok(MapBlock(block));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<IActionResult> Delete(int id)
    {
        var block = await dbContext.AvailabilityBlocks.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }

        dbContext.AvailabilityBlocks.Remove(block);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    private static AvailabilityBlockDto MapBlock(AvailabilityBlock block)
    {
        return new AvailabilityBlockDto
        {
            Id = block.Id,
            ParticipantId = block.ParticipantId,
            StartTime = block.StartTime,
            EndTime = block.EndTime,
            Reason = block.Reason,
            ParticipantName = block.Participant?.FullName ?? string.Empty,
            ParticipantRole = block.Participant?.Role.ToString() ?? string.Empty
        };
    }
}
