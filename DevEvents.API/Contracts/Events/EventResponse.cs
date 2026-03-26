using DevEvents.Domain;

namespace DevEvents.API.Contracts.Events;

public class EventResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public Guid CreatedById { get; set; }
    public string CreatorEmail { get; set; } = string.Empty;
    public EventStatus Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? CancellationReason { get; set; }
    public int ActiveRegistrations { get; set; }
    public int WaitlistRegistrations { get; set; }
    public int AvailableSpots { get; set; }
    public int BookmarkCount { get; set; }
}
