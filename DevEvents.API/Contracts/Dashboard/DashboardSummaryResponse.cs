namespace DevEvents.API.Contracts.Dashboard;

public class DashboardSummaryResponse
{
    public int UpcomingEventsCount { get; set; }
    public int MyCreatedEventsCount { get; set; }
    public int MyActiveRegistrationsCount { get; set; }
    public int MyWaitlistRegistrationsCount { get; set; }
    public int MyBookmarksCount { get; set; }
}
