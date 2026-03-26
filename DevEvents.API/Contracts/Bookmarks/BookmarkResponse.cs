namespace DevEvents.API.Contracts.Bookmarks;

public class BookmarkResponse
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string EventLocation { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
