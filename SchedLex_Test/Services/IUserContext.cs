using System.Security.Claims;

namespace SchedLex_Test.Services;

public interface IUserContext
{
    int? UserId { get; }
    int? ParticipantId { get; }
    string Role { get; }
    bool IsAdmin { get; }
}

public class UserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    public int? UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public string Role => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
    public int? ParticipantId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue("participant_id");
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAdmin => Role == Models.UserRole.Admin.ToString();
}
