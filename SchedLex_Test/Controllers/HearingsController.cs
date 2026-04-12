using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Hearings;
using SchedLex_Test.DTOs.Scheduling;
using SchedLex_Test.Models;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Judge,Assistant,Prosecutor")]
public class HearingsController(AppDbContext dbContext, ISchedulingService schedulingService, IUserContext userContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<HearingDto>>> GetAll()
    {
        var hearings = await dbContext.Hearings
            .Include(x => x.Case)
            .Include(x => x.Courtroom)
            .Include(x => x.ScheduledByUser)
            .Include(x => x.ReviewedByUser)
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        return Ok(hearings.Select(schedulingService.MapHearingDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HearingDto>> GetById(int id)
    {
        var hearing = await dbContext.Hearings
            .Include(x => x.Case)
            .Include(x => x.Courtroom)
            .Include(x => x.ScheduledByUser)
            .Include(x => x.ReviewedByUser)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (hearing is null)
        {
            return NotFound();
        }

        return Ok(schedulingService.MapHearingDto(hearing));
    }

    [HttpPost]
    [Authorize(Roles = "Judge,Assistant")]
    public async Task<ActionResult<HearingDto>> Create(HearingCreateUpdateDto dto)
    {
        var caseRecord = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == dto.CaseId);
        if (caseRecord is null)
        {
            return BadRequest(new { message = "Court case was not found." });
        }

        var courtroom = await dbContext.Courtrooms.FindAsync(dto.CourtroomId);
        if (courtroom is null)
        {
            return BadRequest(new { message = "Courtroom was not found." });
        }

        var isValid = await schedulingService.ValidateSlotAsync(dto.CaseId, dto.CourtroomId, dto.StartTime, dto.EndTime);
        if (!isValid && !(dto.OverrideConflicts && userContext.IsAdmin))
        {
            return Conflict(new { message = "The selected hearing time conflicts with an existing schedule." });
        }

        if (userContext.Role == UserRole.Judge.ToString() && userContext.ParticipantId != caseRecord.JudgeId)
        {
            return Forbid();
        }

        var status = userContext.Role == UserRole.Judge.ToString()
            ? HearingStatus.Approved
            : HearingStatus.PendingReview;

        var hearing = new Hearing
        {
            CaseId = dto.CaseId,
            CourtroomId = dto.CourtroomId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Status = status,
            ScheduledByUserId = userContext.UserId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Hearings.Add(hearing);
        await dbContext.SaveChangesAsync();

        if (hearing.Status == HearingStatus.Approved)
        {
            await schedulingService.EnsureConfirmedHearingBlocksAsync(hearing.Id);
        }

        hearing.Case = caseRecord;
        hearing.Courtroom = courtroom;

        return CreatedAtAction(nameof(GetById), new { id = hearing.Id }, schedulingService.MapHearingDto(hearing));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<HearingDto>> Update(int id, HearingCreateUpdateDto dto)
    {
        var hearing = await dbContext.Hearings
            .Include(x => x.Case)
            .Include(x => x.Courtroom)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (hearing is null)
        {
            return NotFound();
        }

        var caseRecord = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == dto.CaseId);
        if (caseRecord is null)
        {
            return BadRequest(new { message = "Court case was not found." });
        }

        var courtroom = await dbContext.Courtrooms.FindAsync(dto.CourtroomId);
        if (courtroom is null)
        {
            return BadRequest(new { message = "Courtroom was not found." });
        }

        var defenderIds = caseRecord.CaseDefenders.Select(x => x.DefenderId).ToList();
        var hasConflict = await dbContext.Hearings
            .Include(x => x.Case)
            .ThenInclude(x => x!.CaseDefenders)
            .AnyAsync(x =>
                x.Id != id &&
                x.Status != HearingStatus.Cancelled &&
                x.Status != HearingStatus.Rejected &&
                x.StartTime < dto.EndTime &&
                x.EndTime > dto.StartTime &&
                (x.CourtroomId == dto.CourtroomId ||
                 x.Case!.JudgeId == caseRecord.JudgeId ||
                 x.Case.ProsecutorId == caseRecord.ProsecutorId ||
                 x.Case.CaseDefenders.Any(defender => defenderIds.Contains(defender.DefenderId))));

        if (hasConflict && !(dto.OverrideConflicts && userContext.IsAdmin))
        {
            return Conflict(new { message = "The updated hearing conflicts with an existing schedule." });
        }

        hearing.CaseId = dto.CaseId;
        hearing.CourtroomId = dto.CourtroomId;
        hearing.StartTime = dto.StartTime;
        hearing.EndTime = dto.EndTime;
        hearing.Status = dto.Status;
        hearing.Case = caseRecord;
        hearing.Courtroom = courtroom;

        await dbContext.SaveChangesAsync();

        if (hearing.Status == HearingStatus.Approved)
        {
            await schedulingService.EnsureConfirmedHearingBlocksAsync(hearing.Id);
        }

        return Ok(schedulingService.MapHearingDto(hearing));
    }

    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = "Judge")]
    public async Task<ActionResult<SchedulingResultDto>> Confirm(int id)
    {
        var result = await schedulingService.ConfirmHearingAsync(id);
        if (!result.Success)
        {
            if (result.Message == "Hearing was not found.")
            {
                return NotFound(result);
            }

            if (result.Message == "You are not allowed to confirm this hearing.")
            {
                return Forbid();
            }

            return Conflict(result);
        }

        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var hearing = await dbContext.Hearings.FindAsync(id);
        if (hearing is null)
        {
            return NotFound();
        }

        dbContext.Hearings.Remove(hearing);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }
}
