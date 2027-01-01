namespace NexScholar.Web.Models;

public sealed record DashboardCountItem(
    string Key,
    string Label,
    int Count,
    string BadgeClass,
    string BarClass,
    string? SubText = null);

public sealed record DashboardAlertItem(
    string Message,
    string LinkText,
    string Url,
    string AlertClass);

public class DashboardViewModel
{
    public string Role { get; set; } = "Participant";
    public string DisplayName { get; set; } = "User";
    public string Email { get; set; } = string.Empty;
    public DateTime GeneratedAtMYT { get; set; } = EventTime.NowMYT;
    public int AutoClosedCount { get; set; }

    // User stats (Administrator)
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int InactiveUsers { get; set; }
    public List<DashboardCountItem> RoleCounts { get; set; } = new();

    // Event stats (scoped by role)
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int DraftEvents { get; set; }
    public int ClosedEvents { get; set; }
    public int OngoingEvents { get; set; }
    public int CompletedEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int FreeEvents { get; set; }
    public int PaidEvents { get; set; }
    public int TotalActiveCapacity { get; set; }
    public int ClosingSoonCount { get; set; }
    public int UnassignedTrainerCount { get; set; }

    public List<DashboardCountItem> StatusCounts { get; set; } = new();
    public List<DashboardAlertItem> AttentionItems { get; set; } = new();
    public List<Event> UpcomingEvents { get; set; } = new();
    public List<EventSession> UpcomingSessions { get; set; } = new();
    public List<EventStatusHistory> RecentHistories { get; set; } = new();
}