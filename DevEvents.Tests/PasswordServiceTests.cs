using DevEvents.Application.Services;

namespace DevEvents.Tests;

public class PasswordServiceTests
{
    [Fact]
    public void HashPassword_ReturnsDifferentValueThanOriginalPassword()
    {
        var service = new PasswordService();

        var hash = service.HashPassword("Password123");

        Assert.NotEqual("Password123", hash);
        Assert.Contains('.', hash);
    }

    [Fact]
    public void VerifyPassword_ReturnsTrue_ForMatchingPassword()
    {
        var service = new PasswordService();
        var hash = service.HashPassword("Password123");

        var isValid = service.VerifyPassword("Password123", hash);

        Assert.True(isValid);
    }

    [Fact]
    public void VerifyPassword_ReturnsFalse_ForWrongPassword()
    {
        var service = new PasswordService();
        var hash = service.HashPassword("Password123");

        var isValid = service.VerifyPassword("WrongPassword", hash);

        Assert.False(isValid);
    }
}
