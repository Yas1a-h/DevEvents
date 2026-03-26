using DevEvents.API.Controllers;
using DevEvents.API.Contracts.Auth;
using DevEvents.Application.Services;
using DevEvents.Domain;
using DevEvents.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DevEvents.Tests;

public class AuthControllerTests
{
    [Fact]
    public async Task Register_AssignsAttendeeRoleByDefault()
    {
        await using var context = CreateContext();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "YourSecretKey1234567890",
                ["Jwt:Issuer"] = "DevEvents",
                ["Jwt:Audience"] = "DevEventsUsers",
                ["Jwt:DurationInMinutes"] = "60"
            })
            .Build();

        var controller = new AuthController(context, new JwtService(configuration), new PasswordService());

        var result = await controller.Register(new RegisterRequest
        {
            Email = "student@example.com",
            Password = "Password123"
        });

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<UserResponse>(okResult.Value);

        Assert.Equal(UserRole.Attendee, response.Role);
    }

    private static DevEventsDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DevEventsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new DevEventsDbContext(options);
    }
}
