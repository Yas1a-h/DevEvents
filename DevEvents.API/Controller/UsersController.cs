using DevEvents.API.Contracts.Users;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly DevEventsDbContext _context;

    public UsersController(DevEventsDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserSummaryResponse>>> GetAll()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserSummaryResponse
            {
                Id = u.Id,
                Email = u.Email,
                Role = u.Role,
                CreatedDate = u.CreatedDate
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpPatch("{id:guid}/role")]
    public async Task<ActionResult<UserSummaryResponse>> UpdateRole(Guid id, [FromBody] UpdateUserRoleRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        user.Role = request.Role;
        await _context.SaveChangesAsync();

        return Ok(new UserSummaryResponse
        {
            Id = user.Id,
            Email = user.Email,
            Role = user.Role,
            CreatedDate = user.CreatedDate
        });
    }
}
