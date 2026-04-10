using System.ComponentModel.DataAnnotations;
using SchedLex_Test.Models;

namespace SchedLex_Test.DTOs.Auth;

public class LoginRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequestDto
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(180)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; } = UserRole.Assistant;

    public int? ParticipantId { get; set; }
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public int? ParticipantId { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserCreateUpdateDto : RegisterRequestDto
{
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
}

public class AdminUserUpdateDto
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(180)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public int? ParticipantId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
}

public class UpdateUserRoleDto
{
    [Required]
    public UserRole Role { get; set; }
}

public class ResetPasswordDto
{
    [Required]
    [MinLength(6)]
    public string TemporaryPassword { get; set; } = string.Empty;

    public bool MustChangePassword { get; set; } = true;
}

public class AccountUpdateLoginDto
{
    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(180)]
    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
}
