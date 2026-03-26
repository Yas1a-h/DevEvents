using DevEvents.API.Contracts.Registrations;
using DevEvents.API.Extensions;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class RegistrationsController : ControllerBase
{
    private readonly DevEventsDbContext _context;

    public RegistrationsController(DevEventsDbContext context)
    {
        _context = context;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<RegistrationResponse>>> GetMyRegistrations()
    {
        var userId = User.GetUserId();

        var registrations = await _context.Registrations
            .AsNoTracking()
            .Include(r => r.Event)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Event!.Date)
            .Select(r => new RegistrationResponse
            {
                Id = r.Id,
                EventId = r.EventId,
                EventTitle = r.Event!.Title,
                EventDate = r.Event.Date,
                EventLocation = r.Event.Location,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return Ok(registrations);
    }
}
