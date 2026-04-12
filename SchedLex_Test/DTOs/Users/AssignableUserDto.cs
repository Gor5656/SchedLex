using SchedLex_Test.Models;

namespace SchedLex_Test.DTOs.Users;

public class AssignableUserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}
