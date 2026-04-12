using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Participants;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Judge,Assistant,Prosecutor")]
public class ParticipantsController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ParticipantDto>>> GetAll()
    {
        var participants = await dbContext.Participants
            .OrderBy(x => x.Role)
            .ThenBy(x => x.FullName)
            .Select(x => new ParticipantDto
            {
                Id = x.Id,
                FullName = x.FullName,
                Role = x.Role
            })
            .ToListAsync();

        return Ok(participants);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ParticipantDto>> GetById(int id)
    {
        var participant = await dbContext.Participants.FindAsync(id);
        if (participant is null)
        {
            return NotFound();
        }

        return Ok(new ParticipantDto
        {
            Id = participant.Id,
            FullName = participant.FullName,
            Role = participant.Role
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ParticipantDto>> Create(ParticipantCreateUpdateDto dto)
    {
        var participant = new Participant
        {
            FullName = dto.FullName.Trim(),
            Role = dto.Role
        };

        dbContext.Participants.Add(participant);
        await dbContext.SaveChangesAsync();

        var result = new ParticipantDto
        {
            Id = participant.Id,
            FullName = participant.FullName,
            Role = participant.Role
        };

        return CreatedAtAction(nameof(GetById), new { id = participant.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ParticipantDto>> Update(int id, ParticipantCreateUpdateDto dto)
    {
        var participant = await dbContext.Participants.FindAsync(id);
        if (participant is null)
        {
            return NotFound();
        }

        participant.FullName = dto.FullName.Trim();
        participant.Role = dto.Role;

        await dbContext.SaveChangesAsync();

        return Ok(new ParticipantDto
        {
            Id = participant.Id,
            FullName = participant.FullName,
            Role = participant.Role
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var participant = await dbContext.Participants.FindAsync(id);
        if (participant is null)
        {
            return NotFound();
        }

        var isAssigned = await dbContext.CourtCases.AnyAsync(x =>
            x.JudgeId == id || x.ProsecutorId == id) ||
            await dbContext.CaseDefenders.AnyAsync(x => x.DefenderId == id);

        if (isAssigned)
        {
            return BadRequest(new { message = "Participant is assigned to a case and cannot be deleted." });
        }

        dbContext.Participants.Remove(participant);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }
}
