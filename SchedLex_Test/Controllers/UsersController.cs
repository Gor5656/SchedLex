using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Auth;
using SchedLex_Test.Models;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/admin/users")]
[Authorize(Roles = "Admin")]
public class UsersController(
    AppDbContext dbContext,
    IAuthService authService,
    IPasswordHasher passwordHasher,
    IUserContext userContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll()
    {
        var users = await dbContext.Users.OrderBy(x => x.Role).ThenBy(x => x.FullName).ToListAsync();
        return Ok(users.Select(authService.MapUser));
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(UserCreateUpdateDto dto)
    {
        var participantResolution = await ResolveParticipantLinkAsync(dto.Role, dto.FullName);
        if (participantResolution.Error is not null)
        {
            return participantResolution.Error;
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Email == email))
        {
            return BadRequest(new { message = "Email must be unique." });
        }

        var user = new AppUser
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = passwordHasher.Hash(dto.Password),
            Role = dto.Role,
            ParticipantId = participantResolution.ParticipantId,
            IsActive = dto.IsActive,
            MustChangePassword = dto.MustChangePassword,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
        return Ok(authService.MapUser(user));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, AdminUserUpdateDto dto)
    {
        var user = await dbContext.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var participantResolution = await ResolveParticipantLinkAsync(dto.Role, dto.FullName);
        if (participantResolution.Error is not null)
        {
            return participantResolution.Error;
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Email == email && x.Id != id))
        {
            return BadRequest(new { message = "Email must be unique." });
        }

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        user.Role = dto.Role;
        user.ParticipantId = participantResolution.ParticipantId;
        user.IsActive = dto.IsActive;
        user.MustChangePassword = dto.MustChangePassword;

        await dbContext.SaveChangesAsync();
        return Ok(authService.MapUser(user));
    }

    [HttpPut("{id:int}/role")]
    public async Task<ActionResult<UserDto>> UpdateRole(int id, UpdateUserRoleDto dto)
    {
        var user = await dbContext.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        user.Role = dto.Role;
        await dbContext.SaveChangesAsync();
        return Ok(authService.MapUser(user));
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<ActionResult<UserDto>> ResetPassword(int id, ResetPasswordDto dto)
    {
        var user = await dbContext.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        user.PasswordHash = passwordHasher.Hash(dto.TemporaryPassword);
        user.MustChangePassword = dto.MustChangePassword;
        await dbContext.SaveChangesAsync();

        return Ok(authService.MapUser(user));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<UserDto>> Delete(int id)
    {
        var user = await dbContext.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (userContext.UserId == id)
        {
            return BadRequest(new { message = "Admins cannot deactivate their own account." });
        }

        user.IsActive = false;
        await dbContext.SaveChangesAsync();
        return Ok(authService.MapUser(user));
    }

    private async Task<(ActionResult? Error, int? ParticipantId)> ResolveParticipantLinkAsync(UserRole role, string fullName)
    {
        var trimmedName = fullName.Trim();

        if (role is not UserRole.Defender and not UserRole.Judge and not UserRole.Prosecutor)
        {
            return (null, null);
        }

        var expectedParticipantRole = role == UserRole.Defender
            ? ParticipantRole.Defender
            : role == UserRole.Prosecutor
                ? ParticipantRole.Prosecutor
                : ParticipantRole.Judge;

        var participant = await dbContext.Participants
            .Where(x => x.Role == expectedParticipantRole && x.FullName == trimmedName)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        if (participant is null)
        {
            participant = new Participant
            {
                FullName = trimmedName,
                Role = expectedParticipantRole
            };

            dbContext.Participants.Add(participant);
            await dbContext.SaveChangesAsync();
        }

        return (null, participant.Id);
    }
}
