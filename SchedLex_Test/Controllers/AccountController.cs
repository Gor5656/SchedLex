using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Auth;
using SchedLex_Test.Services;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountController(AppDbContext dbContext, IUserContext userContext, IAuthService authService, IPasswordHasher passwordHasher) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await GetCurrentUserAsync();
        return user is null ? Unauthorized() : Ok(authService.MapUser(user));
    }

    [HttpPut("update-login")]
    public async Task<ActionResult<UserDto>> UpdateLogin(AccountUpdateLoginDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        var duplicate = await dbContext.Users.AnyAsync(x => x.Id != user.Id && x.Email == email);
        if (duplicate)
        {
            return BadRequest(new { message = "Email must be unique." });
        }

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        await dbContext.SaveChangesAsync();

        return Ok(authService.MapUser(user));
    }

    [HttpPut("change-password")]
    public async Task<ActionResult<UserDto>> ChangePassword(ChangePasswordDto dto)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            return Unauthorized();
        }

        if (!passwordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
        {
            return BadRequest(new { message = "Current password is incorrect." });
        }

        user.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        user.MustChangePassword = false;
        await dbContext.SaveChangesAsync();

        return Ok(authService.MapUser(user));
    }

    private async Task<Models.AppUser?> GetCurrentUserAsync()
    {
        return userContext.UserId is null
            ? null
            : await dbContext.Users.FindAsync(userContext.UserId.Value);
    }
}
