namespace DevEvents.API.Contracts.Events;

public class EventListQuery
{
    public string? Search { get; set; }
    public string? Location { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool IncludePast { get; set; }
    public bool IncludeDraftsAndCancelled { get; set; }
    public bool OnlyAvailable { get; set; }
    public string SortBy { get; set; } = "date";
}
