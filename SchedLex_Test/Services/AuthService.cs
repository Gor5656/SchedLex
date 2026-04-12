using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Auth;
using SchedLex_Test.Models;

namespace SchedLex_Test.Services;

public class AuthService(AppDbContext dbContext, IConfiguration configuration, IPasswordHasher passwordHasher) : IAuthService
{
    public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == email && x.IsActive);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        var participantId = await ResolveParticipantIdAsync(user.Role, user.FullName);
        if (user.ParticipantId != participantId)
        {
            user.ParticipantId = participantId;
            await dbContext.SaveChangesAsync();
        }

        return new AuthResponseDto { Token = CreateToken(user), User = MapUser(user) };
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        var participantId = await ResolveParticipantIdAsync(request.Role, request.FullName);

        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = request.Role,
            ParticipantId = participantId,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return new AuthResponseDto { Token = CreateToken(user), User = MapUser(user) };
    }

    public UserDto MapUser(AppUser user)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword,
            CreatedAt = user.CreatedAt
        };
    }

    private async Task<int?> ResolveParticipantIdAsync(UserRole role, string fullName)
    {
        var trimmedName = fullName.Trim();
        var participantRole = role switch
        {
            UserRole.Defender => ParticipantRole.Defender,
            UserRole.Judge => ParticipantRole.Judge,
            UserRole.Prosecutor => ParticipantRole.Prosecutor,
            _ => (ParticipantRole?)null
        };

        if (participantRole is null)
        {
            return null;
        }

        var participant = await dbContext.Participants
            .Where(x => x.Role == participantRole.Value && x.FullName == trimmedName)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        if (participant is null)
        {
            participant = new Participant
            {
                FullName = trimmedName,
                Role = participantRole.Value
            };

            dbContext.Participants.Add(participant);
            await dbContext.SaveChangesAsync();
        }

        return participant?.Id;
    }

    private string CreateToken(AppUser user)
    {
        var jwt = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("participant_id", user.ParticipantId?.ToString() ?? string.Empty)
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
