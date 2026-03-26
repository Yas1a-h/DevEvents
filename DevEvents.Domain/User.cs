namespace DevEvents.Domain;

public class User
{
    public Guid Id { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Attendee;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Event> CreatedEvents { get; set; } = new List<Event>();
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    public ICollection<EventBookmark> Bookmarks { get; set; } = new List<EventBookmark>();
}
