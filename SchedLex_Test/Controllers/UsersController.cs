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
        var validation = await ValidateParticipantLinkAsync(dto.Role, dto.ParticipantId);
        if (validation is not null)
        {
            return validation;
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
            ParticipantId = dto.ParticipantId,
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

        var validation = await ValidateParticipantLinkAsync(dto.Role, dto.ParticipantId);
        if (validation is not null)
        {
            return validation;
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Email == email && x.Id != id))
        {
            return BadRequest(new { message = "Email must be unique." });
        }

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        user.Role = dto.Role;
        user.ParticipantId = dto.ParticipantId;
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

    private async Task<ActionResult?> ValidateParticipantLinkAsync(UserRole role, int? participantId)
    {
        if (participantId is null)
        {
            return role == UserRole.Defender
                ? BadRequest(new { message = "Defender user accounts must be linked to a defender participant." })
                : null;
        }

        var participant = await dbContext.Participants.FindAsync(participantId.Value);
        if (participant is null)
        {
            return BadRequest(new { message = "Linked participant was not found." });
        }

        if (role == UserRole.Defender && participant.Role != ParticipantRole.Defender)
        {
            return BadRequest(new { message = "Defender user accounts must be linked to a Defender participant." });
        }

        if (role == UserRole.Judge && participant.Role != ParticipantRole.Judge)
        {
            return BadRequest(new { message = "Judge user accounts must be linked to a Judge participant." });
        }

        return null;
    }
}
