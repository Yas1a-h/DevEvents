using DevEvents.API.Contracts.Dashboard;
using DevEvents.API.Extensions;
using DevEvents.Domain;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly DevEventsDbContext _context;

    public DashboardController(DevEventsDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary()
    {
        var userId = User.GetUserId();
        var now = DateTime.UtcNow;

        var response = new DashboardSummaryResponse
        {
            UpcomingEventsCount = await _context.Events.CountAsync(e =>
                e.Date >= now && e.Status == EventStatus.Published),
            MyCreatedEventsCount = await _context.Events.CountAsync(e => e.CreatedById == userId),
            MyActiveRegistrationsCount = await _context.Registrations.CountAsync(r =>
                r.UserId == userId && r.Status == RegistrationStatus.Active),
            MyWaitlistRegistrationsCount = await _context.Registrations.CountAsync(r =>
                r.UserId == userId && r.Status == RegistrationStatus.Waitlist),
            MyBookmarksCount = await _context.EventBookmarks.CountAsync(b => b.UserId == userId)
        };

        return Ok(response);
    }
}
