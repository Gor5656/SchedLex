using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchedLex_Test.Data;
using SchedLex_Test.DTOs.Users;
using SchedLex_Test.Models;

namespace SchedLex_Test.Controllers;

[ApiController]
[Route("api/assignable-users")]
[Authorize(Roles = "Admin,Judge,Assistant,Prosecutor")]
public class AssignableUsersController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssignableUserDto>>> GetAll()
    {
        var users = await dbContext.Users
            .Where(x =>
                x.IsActive &&
                x.Role != UserRole.Admin &&
                (x.Role == UserRole.Assistant || x.ParticipantId != null))
            .OrderBy(x => x.Role)
            .ThenBy(x => x.FullName)
            .Select(x => new AssignableUserDto
            {
                Id = x.Id,
                FullName = x.FullName,
                Email = x.Email,
                Role = x.Role
            })
            .ToListAsync();

        return Ok(users);
    }
}
