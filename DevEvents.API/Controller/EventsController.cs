using DevEvents.API.Contracts.Bookmarks;
using DevEvents.API.Contracts.Events;
using DevEvents.API.Contracts.Registrations;
using DevEvents.API.Extensions;
using DevEvents.Domain;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly DevEventsDbContext _context;

    public EventsController(DevEventsDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponse>>> GetAll([FromQuery] EventListQuery query)
    {
        var eventsQuery = _context.Events
            .AsNoTracking()
            .Include(e => e.CreatedBy)
            .Include(e => e.Registrations)
            .Include(e => e.Bookmarks)
            .AsQueryable();

        if (!query.IncludePast)
        {
            eventsQuery = eventsQuery.Where(e => e.Date >= DateTime.UtcNow);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            eventsQuery = eventsQuery.Where(e =>
                e.Title.ToLower().Contains(search) ||
                e.Description.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Location))
        {
            var location = query.Location.Trim().ToLower();
            eventsQuery = eventsQuery.Where(e => e.Location.ToLower().Contains(location));
        }

        if (query.From.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.Date >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.Date <= query.To.Value);
        }

        if (!query.IncludeDraftsAndCancelled)
        {
            eventsQuery = eventsQuery.Where(e => e.Status == EventStatus.Published);
        }

        eventsQuery = query.SortBy.Trim().ToLowerInvariant() switch
        {
            "title" => eventsQuery.OrderBy(e => e.Title),
            "location" => eventsQuery.OrderBy(e => e.Location).ThenBy(e => e.Date),
            "capacity" => eventsQuery.OrderByDescending(e => e.Capacity).ThenBy(e => e.Date),
            "bookmarks" => eventsQuery.OrderByDescending(e => e.Bookmarks.Count).ThenBy(e => e.Date),
            _ => eventsQuery.OrderBy(e => e.Date)
        };

        var events = await eventsQuery.ToListAsync();
        var mapped = events.Select(MapEvent);

        if (query.OnlyAvailable)
        {
            mapped = mapped.Where(e => e.AvailableSpots > 0);
        }

        return Ok(mapped);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventResponse>> GetById(Guid id)
    {
        var eventEntity = await LoadEventById(id, asNoTracking: true);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (eventEntity.Status != EventStatus.Published && !CanManageEvent(eventEntity))
        {
            return NotFound();
        }

        return Ok(MapEvent(eventEntity));
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<EventResponse>>> GetMyEvents()
    {
        var userId = User.GetUserId();

        var events = await _context.Events
            .AsNoTracking()
            .Include(e => e.CreatedBy)
            .Include(e => e.Registrations)
            .Include(e => e.Bookmarks)
            .Where(e => e.CreatedById == userId)
            .OrderBy(e => e.Date)
            .ToListAsync();

        return Ok(events.Select(MapEvent));
    }

    [Authorize(Roles = $"{nameof(UserRole.Organizer)},{nameof(UserRole.Admin)}")]
    [HttpPost]
    public async Task<ActionResult<EventResponse>> Create([FromBody] CreateEventRequest request)
    {
        if (request.Date <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Event date must be in the future." });
        }

        var userId = User.GetUserId();
        var eventEntity = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Date = request.Date,
            Location = request.Location.Trim(),
            Capacity = request.Capacity,
            CreatedById = userId,
            Status = EventStatus.Draft
        };

        _context.Events.Add(eventEntity);
        await _context.SaveChangesAsync();

        eventEntity = await LoadEventById(eventEntity.Id, asNoTracking: true)
            ?? throw new InvalidOperationException("Created event could not be loaded.");

        return CreatedAtAction(nameof(GetById), new { id = eventEntity.Id }, MapEvent(eventEntity));
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventResponse>> Update(Guid id, [FromBody] UpdateEventRequest request)
    {
        var eventEntity = await LoadEventById(id, asNoTracking: false);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        if (eventEntity.Status == EventStatus.Cancelled)
        {
            return BadRequest(new { message = "Cancelled events cannot be updated." });
        }

        if (request.Date <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Event date must be in the future." });
        }

        var activeRegistrations = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Active);
        if (request.Capacity < activeRegistrations)
        {
            return BadRequest(new { message = "Capacity cannot be less than the number of active registrations." });
        }

        eventEntity.Title = request.Title.Trim();
        eventEntity.Description = request.Description.Trim();
        eventEntity.Date = request.Date;
        eventEntity.Location = request.Location.Trim();
        eventEntity.Capacity = request.Capacity;

        await PromoteWaitlistedUsersAsync(eventEntity);
        await _context.SaveChangesAsync();

        eventEntity = await LoadEventById(id, asNoTracking: true)
            ?? throw new InvalidOperationException("Updated event could not be loaded.");

        return Ok(MapEvent(eventEntity));
    }

    [Authorize]
    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<EventResponse>> Publish(Guid id)
    {
        var eventEntity = await LoadEventById(id, asNoTracking: false);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        if (eventEntity.Status == EventStatus.Cancelled)
        {
            return BadRequest(new { message = "Cancelled events cannot be published." });
        }

        eventEntity.Status = EventStatus.Published;
        eventEntity.PublishedAt = DateTime.UtcNow;
        eventEntity.CancellationReason = null;

        await _context.SaveChangesAsync();

        eventEntity = await LoadEventById(id, asNoTracking: true)
            ?? throw new InvalidOperationException("Published event could not be loaded.");

        return Ok(MapEvent(eventEntity));
    }

    [Authorize]
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<EventResponse>> Cancel(Guid id, [FromBody] CancelEventRequest request)
    {
        var eventEntity = await LoadEventById(id, asNoTracking: false);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        eventEntity.Status = EventStatus.Cancelled;
        eventEntity.CancellationReason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Cancelled by organizer."
            : request.Reason.Trim();

        foreach (var registration in eventEntity.Registrations.Where(r => r.Status != RegistrationStatus.Cancelled))
        {
            registration.Status = RegistrationStatus.Cancelled;
        }

        await _context.SaveChangesAsync();

        eventEntity = await LoadEventById(id, asNoTracking: true)
            ?? throw new InvalidOperationException("Cancelled event could not be loaded.");

        return Ok(MapEvent(eventEntity));
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var eventEntity = await _context.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        _context.Events.Remove(eventEntity);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize]
    [HttpGet("{id:guid}/participants")]
    public async Task<ActionResult<IEnumerable<EventParticipantResponse>>> GetParticipants(Guid id)
    {
        var eventEntity = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        var participants = await _context.Registrations
            .AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.EventId == id)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new EventParticipantResponse
            {
                RegistrationId = r.Id,
                UserId = r.UserId,
                Email = r.User!.Email,
                Role = r.User.Role,
                Status = r.Status,
                RegisteredAt = r.CreatedAt
            })
            .ToListAsync();

        return Ok(participants);
    }

    [Authorize]
    [HttpPatch("{id:guid}/participants/{registrationId:guid}")]
    public async Task<ActionResult<RegistrationResponse>> UpdateParticipantStatus(
        Guid id,
        Guid registrationId,
        [FromBody] UpdateRegistrationStatusRequest request)
    {
        var eventEntity = await LoadEventById(id, asNoTracking: false);
        if (eventEntity == null)
        {
            return NotFound();
        }

        if (!CanManageEvent(eventEntity))
        {
            return Forbid();
        }

        var registration = await _context.Registrations
            .Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.Id == registrationId && r.EventId == id);

        if (registration == null)
        {
            return NotFound();
        }

        if (request.Status == RegistrationStatus.Active)
        {
            var activeCount = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Active && r.Id != registration.Id);
            if (activeCount >= eventEntity.Capacity)
            {
                return BadRequest(new { message = "No free spots available for active registration." });
            }
        }

        registration.Status = request.Status;

        if (request.Status == RegistrationStatus.Cancelled)
        {
            await PromoteWaitlistedUsersAsync(eventEntity);
        }

        await _context.SaveChangesAsync();

        registration = await _context.Registrations
            .AsNoTracking()
            .Include(r => r.Event)
            .FirstAsync(r => r.Id == registration.Id);

        return Ok(MapRegistration(registration));
    }

    [Authorize]
    [HttpPost("{id:guid}/bookmark")]
    public async Task<ActionResult<BookmarkResponse>> AddBookmark(Guid id)
    {
        var eventEntity = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (eventEntity == null || eventEntity.Status != EventStatus.Published)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        var existingBookmark = await _context.EventBookmarks
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.EventId == id && b.UserId == userId);

        if (existingBookmark != null)
        {
            return Conflict(new { message = "Event is already bookmarked." });
        }

        var bookmark = new EventBookmark
        {
            EventId = id,
            UserId = userId
        };

        _context.EventBookmarks.Add(bookmark);
        await _context.SaveChangesAsync();

        bookmark = await _context.EventBookmarks
            .AsNoTracking()
            .Include(b => b.Event)
            .FirstAsync(b => b.Id == bookmark.Id);

        return Ok(MapBookmark(bookmark));
    }

    [Authorize]
    [HttpDelete("{id:guid}/bookmark")]
    public async Task<IActionResult> RemoveBookmark(Guid id)
    {
        var userId = User.GetUserId();
        var bookmark = await _context.EventBookmarks.FirstOrDefaultAsync(b => b.EventId == id && b.UserId == userId);
        if (bookmark == null)
        {
            return NoContent();
        }

        _context.EventBookmarks.Remove(bookmark);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize]
    [HttpPost("{id:guid}/register")]
    public async Task<ActionResult<RegistrationResponse>> Register(Guid id)
    {
        var userId = User.GetUserId();
        var eventEntity = await LoadEventById(id, asNoTracking: false);

        if (eventEntity == null || eventEntity.Status != EventStatus.Published)
        {
            return NotFound();
        }

        if (eventEntity.Date <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Cannot register for an event that has already started or passed." });
        }

        if (eventEntity.CreatedById == userId)
        {
            return BadRequest(new { message = "Event creator cannot register for their own event." });
        }

        var registration = await _context.Registrations
            .Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.EventId == id && r.UserId == userId);

        if (registration != null && registration.Status != RegistrationStatus.Cancelled)
        {
            return Conflict(new { message = "You are already registered for this event." });
        }

        var activeCount = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Active);
        var status = activeCount < eventEntity.Capacity
            ? RegistrationStatus.Active
            : RegistrationStatus.Waitlist;

        if (registration == null)
        {
            registration = new Registration
            {
                EventId = id,
                UserId = userId,
                Status = status
            };

            _context.Registrations.Add(registration);
        }
        else
        {
            registration.Status = status;
            registration.CreatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        registration = await _context.Registrations
            .AsNoTracking()
            .Include(r => r.Event)
            .FirstAsync(r => r.Id == registration.Id);

        return Ok(MapRegistration(registration));
    }

    [Authorize]
    [HttpDelete("{id:guid}/register")]
    public async Task<IActionResult> CancelRegistration(Guid id)
    {
        var userId = User.GetUserId();
        var registration = await _context.Registrations
            .Include(r => r.Event)
            .FirstOrDefaultAsync(r => r.EventId == id && r.UserId == userId);

        if (registration == null)
        {
            return NotFound();
        }

        if (registration.Status == RegistrationStatus.Cancelled)
        {
            return NoContent();
        }

        registration.Status = RegistrationStatus.Cancelled;

        await PromoteWaitlistedUsersAsync(registration.EventId);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<Event?> LoadEventById(Guid id, bool asNoTracking)
    {
        IQueryable<Event> query = _context.Events
            .Include(e => e.CreatedBy)
            .Include(e => e.Registrations)
            .Include(e => e.Bookmarks);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(e => e.Id == id);
    }

    private async Task PromoteWaitlistedUsersAsync(Guid eventId)
    {
        var eventEntity = await LoadEventById(eventId, asNoTracking: false)
            ?? throw new InvalidOperationException("Event not found while promoting waitlisted users.");

        await PromoteWaitlistedUsersAsync(eventEntity);
    }

    private Task PromoteWaitlistedUsersAsync(Event eventEntity)
    {
        if (eventEntity.Status != EventStatus.Published)
        {
            return Task.CompletedTask;
        }

        var activeCount = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Active);
        if (activeCount >= eventEntity.Capacity)
        {
            return Task.CompletedTask;
        }

        var availableSpots = eventEntity.Capacity - activeCount;
        var waitlistedUsers = eventEntity.Registrations
            .Where(r => r.Status == RegistrationStatus.Waitlist)
            .OrderBy(r => r.CreatedAt)
            .Take(availableSpots);

        foreach (var waitlistedUser in waitlistedUsers)
        {
            waitlistedUser.Status = RegistrationStatus.Active;
        }

        return Task.CompletedTask;
    }

    private bool CanManageEvent(Event eventEntity)
    {
        return User.Identity?.IsAuthenticated == true &&
               (eventEntity.CreatedById == User.GetUserId() || User.IsInRole(nameof(UserRole.Admin)));
    }

    private static EventResponse MapEvent(Event eventEntity)
    {
        var activeRegistrations = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Active);
        var waitlistRegistrations = eventEntity.Registrations.Count(r => r.Status == RegistrationStatus.Waitlist);

        return new EventResponse
        {
            Id = eventEntity.Id,
            Title = eventEntity.Title,
            Description = eventEntity.Description,
            Date = eventEntity.Date,
            Location = eventEntity.Location,
            Capacity = eventEntity.Capacity,
            CreatedById = eventEntity.CreatedById,
            CreatorEmail = eventEntity.CreatedBy?.Email ?? string.Empty,
            Status = eventEntity.Status,
            PublishedAt = eventEntity.PublishedAt,
            CancellationReason = eventEntity.CancellationReason,
            ActiveRegistrations = activeRegistrations,
            WaitlistRegistrations = waitlistRegistrations,
            AvailableSpots = Math.Max(0, eventEntity.Capacity - activeRegistrations),
            BookmarkCount = eventEntity.Bookmarks.Count
        };
    }

    private static RegistrationResponse MapRegistration(Registration registration)
    {
        return new RegistrationResponse
        {
            Id = registration.Id,
            EventId = registration.EventId,
            EventTitle = registration.Event?.Title ?? string.Empty,
            EventDate = registration.Event?.Date ?? default,
            EventLocation = registration.Event?.Location ?? string.Empty,
            Status = registration.Status,
            CreatedAt = registration.CreatedAt
        };
    }

    private static BookmarkResponse MapBookmark(EventBookmark bookmark)
    {
        return new BookmarkResponse
        {
            Id = bookmark.Id,
            EventId = bookmark.EventId,
            EventTitle = bookmark.Event?.Title ?? string.Empty,
            EventDate = bookmark.Event?.Date ?? default,
            EventLocation = bookmark.Event?.Location ?? string.Empty,
            CreatedAt = bookmark.CreatedAt
        };
    }
}
