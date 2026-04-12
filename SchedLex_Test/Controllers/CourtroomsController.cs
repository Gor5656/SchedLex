using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Courtrooms;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Judge,Assistant,Prosecutor")]
public class CourtroomsController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourtroomDto>>> GetAll()
    {
        var rooms = await dbContext.Courtrooms
            .OrderBy(x => x.Name)
            .Select(x => new CourtroomDto
            {
                Id = x.Id,
                Name = x.Name,
                Capacity = x.Capacity
            })
            .ToListAsync();

        return Ok(rooms);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourtroomDto>> GetById(int id)
    {
        var room = await dbContext.Courtrooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        return Ok(new CourtroomDto { Id = room.Id, Name = room.Name, Capacity = room.Capacity });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtroomDto>> Create(CourtroomCreateUpdateDto dto)
    {
        var room = new Courtroom
        {
            Name = dto.Name.Trim(),
            Capacity = dto.Capacity
        };

        dbContext.Courtrooms.Add(room);
        await dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, new CourtroomDto
        {
            Id = room.Id,
            Name = room.Name,
            Capacity = room.Capacity
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtroomDto>> Update(int id, CourtroomCreateUpdateDto dto)
    {
        var room = await dbContext.Courtrooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        room.Name = dto.Name.Trim();
        room.Capacity = dto.Capacity;
        await dbContext.SaveChangesAsync();

        return Ok(new CourtroomDto { Id = room.Id, Name = room.Name, Capacity = room.Capacity });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await dbContext.Courtrooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        var hasHearings = await dbContext.Hearings.AnyAsync(x => x.CourtroomId == id);
        if (hasHearings)
        {
            return BadRequest(new { message = "Courtroom is assigned to existing hearings and cannot be deleted." });
        }

        dbContext.Courtrooms.Remove(room);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }
}
