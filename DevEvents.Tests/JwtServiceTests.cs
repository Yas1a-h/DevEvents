using System.IdentityModel.Tokens.Jwt;
using DevEvents.Application.Services;
using DevEvents.Domain;
using Microsoft.Extensions.Configuration;

namespace DevEvents.Tests;

public class JwtServiceTests
{
    [Fact]
    public void GenerateToken_ReturnsJwtToken_WithRoleClaim()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "YourSecretKey1234567890",
            ["Jwt:Issuer"] = "DevEvents",
            ["Jwt:Audience"] = "DevEventsUsers",
            ["Jwt:DurationInMinutes"] = "60"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var service = new JwtService(configuration);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            PasswordHash = "hash",
            Role = UserRole.Organizer
        };

        var token = service.GenerateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(3, token.Split('.').Length);
        Assert.Contains(jwt.Claims, c => c.Type.EndsWith("/role") && c.Value == nameof(UserRole.Organizer));
    }
}
