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
[Authorize(Roles = "Admin,Judge,Assistant,Prosecutor")]
public class CourtCasesController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourtCaseDto>>> GetAll()
    {
        var cases = await LoadCases()
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CaseNumber)
            .ToListAsync();

        var usersByParticipantId = await LoadUsersByParticipantIdAsync(cases);
        return Ok(cases.Select(x => MapCourtCase(x, usersByParticipantId)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourtCaseDto>> GetById(int id)
    {
        var courtCase = await LoadCases().FirstOrDefaultAsync(x => x.Id == id);
        if (courtCase is null)
        {
            return NotFound();
        }

        var usersByParticipantId = await LoadUsersByParticipantIdAsync([courtCase]);
        return Ok(MapCourtCase(courtCase, usersByParticipantId));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Assistant")]
    public async Task<ActionResult<CourtCaseDto>> Create(CourtCaseCreateUpdateDto dto)
    {
        var assignment = await ResolveAssignmentsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (assignment.Error is not null)
        {
            return assignment.Error;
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
            JudgeId = assignment.JudgeParticipantId,
            ProsecutorId = assignment.ProsecutorParticipantId,
            DefenderId = assignment.DefenderParticipantIds[0],
            CaseDefenders = assignment.DefenderParticipantIds.Select(defenderId => new CaseDefender { DefenderId = defenderId }).ToList()
        };

        dbContext.CourtCases.Add(courtCase);
        await dbContext.SaveChangesAsync();

        var saved = await LoadCases().FirstAsync(x => x.Id == courtCase.Id);
        var usersByParticipantId = await LoadUsersByParticipantIdAsync([saved]);
        return CreatedAtAction(nameof(GetById), new { id = saved.Id }, MapCourtCase(saved, usersByParticipantId));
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

        var assignment = await ResolveAssignmentsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (assignment.Error is not null)
        {
            return assignment.Error;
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
        await UpdateParticipantsInternalAsync(courtCase, assignment.JudgeParticipantId, assignment.ProsecutorParticipantId, assignment.DefenderParticipantIds);

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        var usersByParticipantId = await LoadUsersByParticipantIdAsync([saved]);
        return Ok(MapCourtCase(saved, usersByParticipantId));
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

        var assignment = await ResolveAssignmentsAsync(dto.JudgeId, dto.ProsecutorId, dto.DefenderIds);
        if (assignment.Error is not null)
        {
            return assignment.Error;
        }

        await UpdateParticipantsInternalAsync(courtCase, assignment.JudgeParticipantId, assignment.ProsecutorParticipantId, assignment.DefenderParticipantIds);
        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        var usersByParticipantId = await LoadUsersByParticipantIdAsync([saved]);
        return Ok(MapCourtCase(saved, usersByParticipantId));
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

        var defender = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == dto.DefenderId && x.Role == UserRole.Defender && x.ParticipantId != null);
        if (defender?.ParticipantId is null)
        {
            return BadRequest(new { message = "DefenderId must reference an active Defender account." });
        }

        if (!courtCase.CaseDefenders.Any(x => x.DefenderId == defender.ParticipantId.Value))
        {
            courtCase.CaseDefenders.Add(new CaseDefender { CaseId = id, DefenderId = defender.ParticipantId.Value });
            var participantIds = courtCase.CaseDefenders
                .Select(x => x.DefenderId)
                .Append(defender.ParticipantId.Value)
                .Append(courtCase.JudgeId)
                .Append(courtCase.ProsecutorId);
            await MarkConflictingHearingsAsync(id, participantIds);
            await dbContext.SaveChangesAsync();
        }

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        var usersByParticipantId = await LoadUsersByParticipantIdAsync([saved]);
        return Ok(MapCourtCase(saved, usersByParticipantId));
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

        var defender = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == defenderId && x.Role == UserRole.Defender && x.ParticipantId != null);
        if (defender?.ParticipantId is null)
        {
            return NotFound();
        }

        var link = courtCase.CaseDefenders.FirstOrDefault(x => x.DefenderId == defender.ParticipantId.Value);
        if (link is null)
        {
            return NotFound();
        }

        dbContext.CaseDefenders.Remove(link);
        await dbContext.SaveChangesAsync();

        var saved = await LoadCases().FirstAsync(x => x.Id == id);
        var usersByParticipantId = await LoadUsersByParticipantIdAsync([saved]);
        return Ok(MapCourtCase(saved, usersByParticipantId));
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

    private async Task<(ActionResult? Error, int JudgeParticipantId, int ProsecutorParticipantId, List<int> DefenderParticipantIds)> ResolveAssignmentsAsync(int judgeUserId, int prosecutorUserId, IEnumerable<int> defenderUserIds)
    {
        var distinctDefenders = defenderUserIds.Distinct().ToList();
        var ids = distinctDefenders.Append(judgeUserId).Append(prosecutorUserId).Distinct().ToList();
        var users = await dbContext.Users.Where(x => ids.Contains(x.Id) && x.IsActive).ToListAsync();

        var judge = users.FirstOrDefault(x => x.Id == judgeUserId);
        if (judge?.Role != UserRole.Judge || judge.ParticipantId is null)
        {
            return (BadRequest(new { message = "JudgeId must reference an active Judge account." }), 0, 0, []);
        }

        var prosecutor = users.FirstOrDefault(x => x.Id == prosecutorUserId);
        if (prosecutor?.Role != UserRole.Prosecutor || prosecutor.ParticipantId is null)
        {
            return (BadRequest(new { message = "ProsecutorId must reference an active Prosecutor account." }), 0, 0, []);
        }

        if (distinctDefenders.Count == 0)
        {
            return (BadRequest(new { message = "At least one defender is required." }), 0, 0, []);
        }

        var defenders = users.Where(x => distinctDefenders.Contains(x.Id)).ToList();
        if (defenders.Count != distinctDefenders.Count || defenders.Any(x => x.Role != UserRole.Defender || x.ParticipantId is null))
        {
            return (BadRequest(new { message = "Every defender id must reference an active Defender account." }), 0, 0, []);
        }

        return (null, judge.ParticipantId.Value, prosecutor.ParticipantId.Value, defenders.Select(x => x.ParticipantId!.Value).Distinct().ToList());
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

    private async Task<Dictionary<int, AppUser>> LoadUsersByParticipantIdAsync(IEnumerable<CourtCase> courtCases)
    {
        var participantIds = courtCases
            .SelectMany(courtCase => courtCase.CaseDefenders.Select(x => x.DefenderId).Append(courtCase.JudgeId).Append(courtCase.ProsecutorId))
            .Distinct()
            .ToList();

        var users = await dbContext.Users
            .Where(x => x.ParticipantId.HasValue && participantIds.Contains(x.ParticipantId.Value))
            .OrderBy(x => x.Id)
            .ToListAsync();

        return users
            .GroupBy(x => x.ParticipantId!.Value)
            .ToDictionary(x => x.Key, x => x.First());
    }

    private static CourtCaseDto MapCourtCase(CourtCase courtCase, IReadOnlyDictionary<int, AppUser> usersByParticipantId)
    {
        usersByParticipantId.TryGetValue(courtCase.JudgeId, out var judge);
        usersByParticipantId.TryGetValue(courtCase.ProsecutorId, out var prosecutor);

        var defenderUsers = courtCase.CaseDefenders
            .Select(x => usersByParticipantId.TryGetValue(x.DefenderId, out var defender) ? defender : null)
            .Where(x => x is not null)
            .OrderBy(x => x!.FullName)
            .ToList();

        return new CourtCaseDto
        {
            Id = courtCase.Id,
            CaseNumber = courtCase.CaseNumber,
            Title = courtCase.Title,
            DurationMinutes = courtCase.DurationMinutes,
            Priority = courtCase.Priority,
            JudgeId = judge?.Id ?? 0,
            ProsecutorId = prosecutor?.Id ?? 0,
            DefenderIds = defenderUsers.Select(x => x!.Id).ToList(),
            JudgeName = judge?.FullName ?? string.Empty,
            ProsecutorName = prosecutor?.FullName ?? string.Empty,
            DefenderNames = defenderUsers.Select(x => x!.FullName).ToList()
        };
    }
}
