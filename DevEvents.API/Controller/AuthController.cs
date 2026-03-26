using DevEvents.API.Contracts.Auth;
using DevEvents.API.Extensions;
using DevEvents.Application.Services;
using DevEvents.Domain;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DevEventsDbContext _context;
    private readonly JwtService _jwtService;
    private readonly PasswordService _passwordService;

    public AuthController(
        DevEventsDbContext context,
        JwtService jwtService,
        PasswordService passwordService)
    {
        _context = context;
        _jwtService = jwtService;
        _passwordService = passwordService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var userExists = await _context.Users.AnyAsync(u => u.Email == normalizedEmail);

        if (userExists)
        {
            return Conflict(new { message = "User with this email already exists." });
        }

        var user = new User
        {
            Email = normalizedEmail,
            PasswordHash = _passwordService.HashPassword(request.Password),
            Role = UserRole.Attendee
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(MapUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user == null || !_passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Unauthorized();
        }

        var token = _jwtService.GenerateToken(user);

        return Ok(new AuthResponse { Token = token });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponse>> Me()
    {
        var userId = User.GetUserId();
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound();
        }

        return Ok(new UserProfileResponse
        {
            Id = user.Id,
            Email = user.Email,
            Role = user.Role,
            CreatedDate = user.CreatedDate
        });
    }

    private static UserResponse MapUser(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            Role = user.Role,
            CreatedDate = user.CreatedDate
        };
    }
}
