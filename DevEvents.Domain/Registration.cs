namespace DevEvents.Domain;

public enum RegistrationStatus
{
    Active,
    Waitlist,
    Cancelled
}

public class Registration
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid EventId { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Event? Event { get; set; }
}
