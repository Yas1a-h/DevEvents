using DevEvents.API.Contracts.Bookmarks;
using DevEvents.API.Extensions;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BookmarksController : ControllerBase
{
    private readonly DevEventsDbContext _context;

    public BookmarksController(DevEventsDbContext context)
    {
        _context = context;
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<BookmarkResponse>>> GetMine()
    {
        var userId = User.GetUserId();

        var bookmarks = await _context.EventBookmarks
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookmarkResponse
            {
                Id = b.Id,
                EventId = b.EventId,
                EventTitle = b.Event!.Title,
                EventDate = b.Event.Date,
                EventLocation = b.Event.Location,
                CreatedAt = b.CreatedAt
            })
            .ToListAsync();

        return Ok(bookmarks);
    }
}
