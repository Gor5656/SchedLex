using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.CourtroomAvailability;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/courtroom-availability")]
[Authorize(Roles = "Admin,Assistant")]
public class CourtroomAvailabilityController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Judge,Assistant")]
    public async Task<ActionResult<IEnumerable<CourtroomAvailabilityDto>>> GetAll()
    {
        var blocks = await dbContext.CourtroomAvailabilities
            .Include(x => x.Courtroom)
            .OrderBy(x => x.StartTime)
            .Select(x => new CourtroomAvailabilityDto
            {
                Id = x.Id,
                CourtroomId = x.CourtroomId,
                CourtroomName = x.Courtroom!.Name,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Reason = x.Reason
            })
            .ToListAsync();

        return Ok(blocks);
    }

    [HttpPost]
    public async Task<ActionResult<CourtroomAvailabilityDto>> Create(CourtroomAvailabilityCreateUpdateDto dto)
    {
        var courtroom = await dbContext.Courtrooms.FindAsync(dto.CourtroomId);
        if (courtroom is null)
        {
            return BadRequest(new { message = "Courtroom was not found." });
        }

        var overlaps = await dbContext.CourtroomAvailabilities.AnyAsync(x =>
            x.CourtroomId == dto.CourtroomId &&
            dto.StartTime < x.EndTime &&
            dto.EndTime > x.StartTime);

        if (overlaps)
        {
            return Conflict(new { message = "Courtroom availability block overlaps an existing block." });
        }

        var block = new CourtroomAvailability
        {
            CourtroomId = dto.CourtroomId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = dto.Reason.Trim()
        };

        dbContext.CourtroomAvailabilities.Add(block);
        await dbContext.SaveChangesAsync();

        return Ok(new CourtroomAvailabilityDto
        {
            Id = block.Id,
            CourtroomId = block.CourtroomId,
            CourtroomName = courtroom.Name,
            StartTime = block.StartTime,
            EndTime = block.EndTime,
            Reason = block.Reason
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var block = await dbContext.CourtroomAvailabilities.FindAsync(id);
        if (block is null)
        {
            return NotFound();
        }

        dbContext.CourtroomAvailabilities.Remove(block);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }
}
