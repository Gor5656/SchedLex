using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.CourtCases;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/cases")]
[Authorize(Roles = "Admin,Judge,Assistant")]
public class CourtCasesController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourtCaseDto>>> GetAll()
    {
        var cases = await LoadCases()
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CaseNumber)
            .ToListAsync();

        return Ok(cases.Select(MapCourtCase));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourtCaseDto>> GetById(int id)
    {
        var courtCase = await LoadCases().FirstOrDefaultAsync(x => x.Id == id);
        return courtCase is null ? NotFound() : Ok(MapCourtCase(courtCase));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> Create(CourtCaseCreateUpdateDto dto)
    {
        var validation = await ValidateParticipantsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (validation is not null)
        {
            return validation;
        }

        var caseExists = await dbContext.CourtCases.AnyAsync(x => x.CaseNumber == dto.CaseNumber.Trim());
        if (caseExists)
        {
            return BadRequest(new { message = "Case number must be unique." });
        }

        var distinctDefenders = dto.DefenderIds.Distinct().ToList();
        var courtCase = new CourtCase
        {
            CaseNumber = dto.CaseNumber.Trim(),
            Title = dto.Title.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Priority = dto.Priority,
            JudgeId = dto.JudgeId,
            ProsecutorId = dto.ProsecutorId,
            DefenderId = distinctDefenders[0],
            CaseDefenders = distinctDefenders.Select(defenderId => new CaseDefender { DefenderId = defenderId }).ToList()
        };

        dbContext.CourtCases.Add(courtCase);
        await dbContext.SaveChangesAsync();

        var saved = await LoadCases().FirstAsync(x => x.Id == courtCase.Id);
        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, MapCourtCase(saved));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> Update(int id, CourtCaseCreateUpdateDto dto)
    {
        var courtCase = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (courtCase is null)
        {
            return NotFound();
        }

        var validation = await ValidateParticipantsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (validation is not null)
        {
            return validation;
        }

        var duplicateCaseNumber = await dbContext.CourtCases.AnyAsync(x => x.CaseNumber == dto.CaseNumber.Trim() && x.Id != id);
        if (duplicateCaseNumber)
        {
            return BadRequest(new { message = "Case number must be unique." });
        }

        courtCase.CaseNumber = dto.CaseNumber.Trim();
        courtCase.Title = dto.Title.Trim();
        courtCase.DurationMinutes = dto.DurationMinutes;
        courtCase.Priority = dto.Priority;
        await UpdateParticipantsInternalAsync(courtCase, dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        return Ok(MapCourtCase(saved));
    }

    [HttpPut("{id:int}/participants")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> UpdateParticipants(int id, CaseParticipantsUpdateDto dto)
    {
        var courtCase = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (courtCase is null)
        {
            return NotFound();
        }

        var validation = await ValidateParticipantsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (validation is not null)
        {
            return validation;
        }

        await UpdateParticipantsInternalAsync(courtCase, dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        return Ok(MapCourtCase(saved));
    }

    [HttpPost("{id:int}/defenders")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> AddDefender(int id, AddDefenderDto dto)
    {
        var courtCase = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (courtCase is null)
        {
            return NotFound();
        }

        var defender = await dbContext.Participants.FindAsync(dto.DefenderId);
        if (defender?.Role != ParticipantRole.Defender)
        {
            return BadRequest(new { message = "DefenderId must reference a participant with the Defender role." });
        }

        if (!courtCase.CaseDefenders.Any(x => x.DefenderId == dto.DefenderId))
        {
            courtCase.CaseDefenders.Add(new CaseDefender { CaseId = id, DefenderId = dto.DefenderId });
            var participantIds = courtCase.CaseDefenders
                .Select(x => x.DefenderId)
                .Append(dto.DefenderId)
                .Append(courtCase.JudgeId)
                .Append(courtCase.ProsecutorId);
            await MarkConflictingHearingsAsync(id, participantIds);
            await dbContext.SaveChangesAsync();
        }

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        return Ok(MapCourtCase(saved));
    }

    [HttpDelete("{id:int}/defenders/{defenderId:int}")]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> RemoveDefender(int id, int defenderId)
    {
        var courtCase = await dbContext.CourtCases
            .Include(x => x.CaseDefenders)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (courtCase is null)
        {
            return NotFound();
        }

        if (courtCase.CaseDefenders.Count <= 1)
        {
            return BadRequest(new { message = "A case must keep at least one defender." });
        }

        var link = courtCase.CaseDefenders.FirstOrDefault(x => x.DefenderId == defenderId);
        if (link is null)
        {
            return NotFound();
        }

        dbContext.CaseDefenders.Remove(link);
        await dbContext.SaveChangesAsync();

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        return Ok(MapCourtCase(saved));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var courtCase = await dbContext.CourtCases.FindAsync(id);
        if (courtCase is null)
        {
            return NotFound();
        }

        dbContext.CourtCases.Remove(courtCase);
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    private IQueryable<CourtCase> LoadCases()
    {
        return dbContext.CourtCases
            .Include(x => x.Judge)
            .Include(x => x.Prosecutor)
            .Include(x => x.CaseDefenders)
            .ThenInclude(x => x.Defender);
    }

    private async Task UpdateParticipantsInternalAsync(CourtCase courtCase, int judgeId, int prosecutorId, IEnumerable<int> defenderIds)
    {
        var distinctDefenders = defenderIds.Distinct().ToList();
        courtCase.JudgeId = judgeId;
        courtCase.ProsecutorId = prosecutorId;
        courtCase.DefenderId = distinctDefenders[0];

        var existing = courtCase.CaseDefenders.ToList();
        dbContext.CaseDefenders.RemoveRange(existing.Where(x => !distinctDefenders.Contains(x.DefenderId)));

        foreach (var defenderId in distinctDefenders.Where(defenderId => existing.All(x => x.DefenderId != defenderId)))
        {
            courtCase.CaseDefenders.Add(new CaseDefender { CaseId = courtCase.Id, DefenderId = defenderId });
        }

        await MarkConflictingHearingsAsync(courtCase.Id, distinctDefenders.Append(judgeId).Append(prosecutorId));
        await dbContext.SaveChangesAsync();
    }

    private async Task<ActionResult?> ValidateParticipantsAsync(int judgeId, int prosecutorId, IEnumerable<int> defenderIds)
    {
        var distinctDefenders = defenderIds.Distinct().ToList();
        var ids = distinctDefenders.Append(judgeId).Append(prosecutorId).Distinct().ToList();
        var participants = await dbContext.Participants.Where(x => ids.Contains(x.Id)).ToListAsync();

        if (participants.FirstOrDefault(x => x.Id == judgeId)?.Role != ParticipantRole.Judge)
        {
            return BadRequest(new { message = "JudgeId must reference a participant with the Judge role." });
        }

        if (participants.FirstOrDefault(x => x.Id == prosecutorId)?.Role != ParticipantRole.Prosecutor)
        {
            return BadRequest(new { message = "ProsecutorId must reference a participant with the Prosecutor role." });
        }

        if (distinctDefenders.Count == 0)
        {
            return BadRequest(new { message = "At least one defender is required." });
        }

        var validDefenderCount = participants.Count(x => distinctDefenders.Contains(x.Id) && x.Role == ParticipantRole.Defender);
        if (validDefenderCount != distinctDefenders.Count)
        {
            return BadRequest(new { message = "Every defender id must reference a participant with the Defender role." });
        }

        return null;
    }

    private async Task MarkConflictingHearingsAsync(int caseId, IEnumerable<int> participantIds)
    {
        var ids = participantIds.Distinct().ToList();
        var hearings = await dbContext.Hearings
            .Where(x => x.CaseId == caseId && x.Status != HearingStatus.Cancelled && x.Status != HearingStatus.Rejected)
            .ToListAsync();

        foreach (var hearing in hearings)
        {
            var hasBusyBlockConflict = await dbContext.AvailabilityBlocks.AnyAsync(x =>
                ids.Contains(x.ParticipantId) &&
                hearing.StartTime < x.EndTime &&
                hearing.EndTime > x.StartTime);

            var otherHearings = await dbContext.Hearings
                .Include(x => x.Case)
                .ThenInclude(x => x!.CaseDefenders)
                .Where(x =>
                    x.CaseId != caseId &&
                    x.Status != HearingStatus.Cancelled &&
                    x.Status != HearingStatus.Rejected &&
                    hearing.StartTime < x.EndTime &&
                    hearing.EndTime > x.StartTime)
                .ToListAsync();

            var hasOtherHearingConflict = otherHearings.Any(other =>
                other.Case is not null &&
                (ids.Contains(other.Case.JudgeId) ||
                 ids.Contains(other.Case.ProsecutorId) ||
                 other.Case.CaseDefenders.Any(defender => ids.Contains(defender.DefenderId))));

            if (hasBusyBlockConflict || hasOtherHearingConflict)
            {
                hearing.Status = HearingStatus.Conflict;
                hearing.ReviewNotes = "Participant update created an availability conflict. Rescheduling is recommended.";
            }
        }
    }

    private static CourtCaseDto MapCourtCase(CourtCase courtCase)
    {
        var defenders = courtCase.CaseDefenders
            .Where(x => x.Defender is not null)
            .OrderBy(x => x.Defender!.FullName)
            .ToList();

        return new CourtCaseDto
        {
            Id = courtCase.Id,
            CaseNumber = courtCase.CaseNumber,
            Title = courtCase.Title,
            DurationMinutes = courtCase.DurationMinutes,
            Priority = courtCase.Priority,
            JudgeId = courtCase.JudgeId,
            ProsecutorId = courtCase.ProsecutorId,
            DefenderIds = defenders.Select(x => x.DefenderId).ToList(),
            JudgeName = courtCase.Judge?.FullName ?? string.Empty,
            ProsecutorName = courtCase.Prosecutor?.FullName ?? string.Empty,
            DefenderNames = defenders.Select(x => x.Defender!.FullName).ToList()
        };
    }
}
