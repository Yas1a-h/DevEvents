namespace DevEvents.Domain;

public class Event
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public Guid CreatedById { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;
    public DateTime? PublishedAt { get; set; }
    public string? CancellationReason { get; set; }

    public User? CreatedBy { get; set; }
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    public ICollection<EventBookmark> Bookmarks { get; set; } = new List<EventBookmark>();
}
