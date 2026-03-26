using DevEvents.Domain;

namespace DevEvents.API.Contracts.Events;

public class EventParticipantResponse
{
    public Guid RegistrationId { get; set; }
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public RegistrationStatus Status { get; set; }
    public DateTime RegisteredAt { get; set; }
}
