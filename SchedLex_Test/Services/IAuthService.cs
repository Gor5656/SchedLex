using SchedLex_Test.DTOs.Auth;

namespace SchedLex_Test.Services;

public interface IAuthService
{
    Task<AuthResponseDto?> LoginAsync(LoginRequestDto request);
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request);
    UserDto MapUser(Models.AppUser user);
}
