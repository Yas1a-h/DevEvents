using DevEvents.Domain;

namespace DevEvents.API.Contracts.Users;

public class UserSummaryResponse
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedDate { get; set; }
}
