using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NexScholar.Web.Models;

public static class DeliveryModes
{
    public const string Physical = "Physical";
    public const string Online = "Online";
    public static readonly string[] All = [Physical, Online];
}

public static class EventStatuses
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string RegistrationClosed = "RegistrationClosed";
    public const string Ongoing = "Ongoing";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All =
    [
        Draft, Published, RegistrationClosed, Ongoing, Completed, Cancelled
    ];

    public static string DisplayName(string status) => status switch
    {
        RegistrationClosed => "Registration Closed",
        _ => status
    };

    public static string BadgeClass(string status) => status switch
    {
        Published => "bg-success-subtle text-success",
        RegistrationClosed => "bg-warning-subtle text-warning-emphasis",
        Ongoing => "bg-primary-subtle text-primary",
        Completed => "bg-info-subtle text-info-emphasis",
        Cancelled => "bg-danger-subtle text-danger",
        _ => "bg-secondary-subtle text-secondary"
    };

    public sealed record StatusTransition(
        string ToStatus,
        string Label,
        string ButtonClass,
        bool RequiresRemarks,
        string Description);

    public static IReadOnlyList<StatusTransition> GetAllowedTransitions(string currentStatus) => currentStatus switch
    {
        Draft =>
        [
            new(Published, "Publish Event", "btn-primary", false, "Make this workshop visible to participants."),
            new(Cancelled, "Cancel Event", "btn-outline-danger", true, "Cancel this draft event and log the reason.")
        ],
        Published =>
        [
            new(RegistrationClosed, "Close Registration", "btn-outline-warning", true, "Stop accepting new bookings. Once Payments is integrated, remaining queued applicants will be queued for refund."),
            new(Cancelled, "Cancel Event", "btn-outline-danger", true, "Cancel this published event. Once Payments is integrated, paid bookings will be refunded automatically.")
        ],
        RegistrationClosed =>
        [
            new(Ongoing, "Start Event", "btn-primary", false, "Mark this workshop as currently running."),
            new(Cancelled, "Cancel Event", "btn-outline-danger", true, "Cancel this event and record the cancellation reason.")
        ],
        Ongoing =>
        [
            new(Completed, "Mark Completed", "btn-success", false, "Finish the workshop and unlock post-event workflows."),
            new(Cancelled, "Cancel Event", "btn-outline-danger", true, "Cancel this workshop mid-run and record the reason.")
        ],
        _ => []
    };
}

public static class EventTime
{
    // Malaysia has no DST, so UTC+8 works reliably across Windows/Linux/Docker.
    public static DateTime NowMYT => DateTime.UtcNow.AddHours(8);

    public static string FormatMYT(DateTime utcDateTime) =>
        utcDateTime.AddHours(8).ToString("dd MMM yyyy, h:mm tt") + " MYT";
}

public class Event
{
    [Key]
    public int EventID { get; set; }

    [Required]
    public string OrganiserID { get; set; } = string.Empty;

    public string? TrainerID { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required]
    [Range(0, 9999999)]
    public int FeeSen { get; set; } = 0; // Stored in sen (RM50 = 5000)

    [NotMapped]
    public decimal FeeRM => FeeSen / 100m;

    [Required]
    [StringLength(10)]
    public string Currency { get; set; } = "MYR";

    [Required]
    [Range(1, 10000)]
    public int Capacity { get; set; }

    [Required]
    [DataType(DataType.DateTime)]
    public DateTime RegistrationDeadline { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = EventStatuses.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // Computed summaries derived from Sessions (not stored in Events table — keeps 3NF)
    [NotMapped]
    public DateTime? StartsAt => Sessions.Count == 0 ? null : Sessions.Min(s => s.StartsAt);

    [NotMapped]
    public DateTime? EndsAt => Sessions.Count == 0 ? null : Sessions.Max(s => s.EndsAt);

    [NotMapped]
    public string DeliverySummary
    {
        get
        {
            if (Sessions.Count == 0) return "TBA";
            var hasPhysical = Sessions.Any(s => s.DeliveryMode == DeliveryModes.Physical);
            var hasOnline = Sessions.Any(s => s.DeliveryMode == DeliveryModes.Online);
            if (hasPhysical && hasOnline) return "Hybrid";
            return hasOnline ? DeliveryModes.Online : DeliveryModes.Physical;
        }
    }

    // Navigation properties
    [ForeignKey(nameof(OrganiserID))]
    public ApplicationUser? Organiser { get; set; }

    [ForeignKey(nameof(TrainerID))]
    public ApplicationUser? Trainer { get; set; }

    public ICollection<EventSession> Sessions { get; set; } = new List<EventSession>();
    public ICollection<EventStatusHistory> StatusHistories { get; set; } = new List<EventStatusHistory>();
}

public class EventSession
{
    [Key]
    public int SessionID { get; set; }

    [Required]
    public int EventID { get; set; }

    [StringLength(120)]
    public string? SessionTitle { get; set; }

    [Required]
    public DateTime StartsAt { get; set; }

    [Required]
    public DateTime EndsAt { get; set; }

    [Required]
    [StringLength(20)]
    public string DeliveryMode { get; set; } = DeliveryModes.Physical; // Physical, Online

    [StringLength(250)]
    public string? Venue { get; set; }

    [StringLength(500)]
    public string? MeetingLink { get; set; }

    [ForeignKey(nameof(EventID))]
    public Event? Event { get; set; }
}

public class EventStatusHistory
{
    [Key]
    public int StatusHistoryID { get; set; }

    [Required]
    public int EventID { get; set; }

    [StringLength(30)]
    public string? FromStatus { get; set; } // null on creation

    [Required]
    [StringLength(30)]
    public string ToStatus { get; set; } = EventStatuses.Draft;

    public string? ChangedByID { get; set; } // null when triggered by automated deadline check

    [Required]
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    public string? Remarks { get; set; }

    [ForeignKey(nameof(EventID))]
    public Event? Event { get; set; }

    [ForeignKey(nameof(ChangedByID))]
    public ApplicationUser? ChangedBy { get; set; }
}