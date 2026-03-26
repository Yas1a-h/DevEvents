using System.Security.Claims;
using DevEvents.API.Controllers;
using DevEvents.API.Contracts.Bookmarks;
using DevEvents.API.Contracts.Registrations;
using DevEvents.Domain;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevEvents.Tests;

public class EventsControllerTests
{
    [Fact]
    public async Task Register_WhenCapacityIsFull_AddsUserToWaitlist()
    {
        await using var context = CreateContext();

        var owner = CreateUser("owner@example.com", UserRole.Organizer);
        var firstAttendee = CreateUser("first@example.com");
        var secondAttendee = CreateUser("second@example.com");
        context.Users.AddRange(owner, firstAttendee, secondAttendee);

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Architecture Meetup",
            Description = "DDD basics",
            Date = DateTime.UtcNow.AddDays(3),
            Location = "Warsaw",
            Capacity = 1,
            CreatedById = owner.Id,
            Status = EventStatus.Published,
            PublishedAt = DateTime.UtcNow
        };

        context.Events.Add(eventEntity);
        context.Registrations.Add(new Registration
        {
            Id = Guid.NewGuid(),
            EventId = eventEntity.Id,
            UserId = firstAttendee.Id,
            Status = RegistrationStatus.Active
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context, secondAttendee.Id, UserRole.Attendee);

        var result = await controller.Register(eventEntity.Id);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<RegistrationResponse>(okResult.Value);

        Assert.Equal(RegistrationStatus.Waitlist, response.Status);
    }

    [Fact]
    public async Task CancelRegistration_PromotesFirstWaitlistedUser()
    {
        await using var context = CreateContext();

        var owner = CreateUser("owner@example.com", UserRole.Organizer);
        var activeUser = CreateUser("active@example.com");
        var waitlistedUser = CreateUser("wait@example.com");
        context.Users.AddRange(owner, activeUser, waitlistedUser);

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Backend Lab",
            Description = "Testing registrations",
            Date = DateTime.UtcNow.AddDays(5),
            Location = "Krakow",
            Capacity = 1,
            CreatedById = owner.Id,
            Status = EventStatus.Published,
            PublishedAt = DateTime.UtcNow
        };

        var activeRegistration = new Registration
        {
            Id = Guid.NewGuid(),
            EventId = eventEntity.Id,
            UserId = activeUser.Id,
            Status = RegistrationStatus.Active,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10)
        };

        var waitlistRegistration = new Registration
        {
            Id = Guid.NewGuid(),
            EventId = eventEntity.Id,
            UserId = waitlistedUser.Id,
            Status = RegistrationStatus.Waitlist,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5)
        };

        context.Events.Add(eventEntity);
        context.Registrations.AddRange(activeRegistration, waitlistRegistration);
        await context.SaveChangesAsync();

        var controller = CreateController(context, activeUser.Id, UserRole.Attendee);

        var result = await controller.CancelRegistration(eventEntity.Id);

        Assert.IsType<NoContentResult>(result);

        var promotedRegistration = await context.Registrations
            .FirstAsync(r => r.Id == waitlistRegistration.Id);

        Assert.Equal(RegistrationStatus.Active, promotedRegistration.Status);
    }

    [Fact]
    public async Task AddBookmark_CreatesBookmarkForPublishedEvent()
    {
        await using var context = CreateContext();

        var owner = CreateUser("owner@example.com", UserRole.Organizer);
        var attendee = CreateUser("attendee@example.com");
        context.Users.AddRange(owner, attendee);

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            Title = "API Meetup",
            Description = "Bookmarks demo",
            Date = DateTime.UtcNow.AddDays(4),
            Location = "Gdansk",
            Capacity = 10,
            CreatedById = owner.Id,
            Status = EventStatus.Published,
            PublishedAt = DateTime.UtcNow
        };

        context.Events.Add(eventEntity);
        await context.SaveChangesAsync();

        var controller = CreateController(context, attendee.Id, UserRole.Attendee);

        var result = await controller.AddBookmark(eventEntity.Id);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<BookmarkResponse>(okResult.Value);

        Assert.Equal(eventEntity.Id, response.EventId);
        Assert.Single(context.EventBookmarks);
    }

    private static EventsController CreateController(DevEventsDbContext context, Guid userId, UserRole role)
    {
        var controller = new EventsController(context);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                        new Claim(ClaimTypes.Role, role.ToString())
                    },
                    "TestAuth"))
            }
        };

        return controller;
    }

    private static User CreateUser(string email, UserRole role = UserRole.Attendee)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = "hash",
            Role = role
        };
    }

    private static DevEventsDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DevEventsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new DevEventsDbContext(options);
    }
}
