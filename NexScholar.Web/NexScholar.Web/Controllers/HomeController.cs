using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;
using NexScholar.Web.Models;

namespace NexScholar.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account");
        }

        var autoClosedCount = await AutoCloseExpiredEventsAsync();
        var currentUser = await _userManager.GetUserAsync(User);
        var userId = currentUser?.Id ?? _userManager.GetUserId(User) ?? string.Empty;
        var nowMYT = EventTime.NowMYT;

        var role = User.IsInRole("Administrator") ? "Administrator"
                 : User.IsInRole("Organiser") ? "Organiser"
                 : User.IsInRole("Trainer") ? "Trainer"
                 : "Participant";

        var vm = new DashboardViewModel
        {
            Role = role,
            DisplayName = string.IsNullOrWhiteSpace(currentUser?.FullName)
                ? (User.Identity?.Name ?? "User")
                : currentUser.FullName,
            Email = currentUser?.Email ?? User.Identity?.Name ?? string.Empty,
            GeneratedAtMYT = nowMYT,
            AutoClosedCount = autoClosedCount
        };

        var eventsQuery = _context.Events
            .Include(e => e.Organiser)
            .Include(e => e.Trainer)
            .Include(e => e.Sessions)
            .AsNoTracking();

        if (role == "Organiser")
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserID == userId);
        }
        else if (role == "Trainer")
        {
            eventsQuery = eventsQuery.Where(e => e.TrainerID == userId);
        }
        else if (role == "Participant")
        {
            eventsQuery = eventsQuery.Where(e =>
                e.Status == EventStatuses.Published &&
                e.RegistrationDeadline > nowMYT);
        }

        var scopedEvents = await eventsQuery.ToListAsync();

        vm.TotalEvents = scopedEvents.Count;
        vm.DraftEvents = scopedEvents.Count(e => e.Status == EventStatuses.Draft);
        vm.PublishedEvents = scopedEvents.Count(e => e.Status == EventStatuses.Published);
        vm.ClosedEvents = scopedEvents.Count(e => e.Status == EventStatuses.RegistrationClosed);
        vm.OngoingEvents = scopedEvents.Count(e => e.Status == EventStatuses.Ongoing);
        vm.CompletedEvents = scopedEvents.Count(e => e.Status == EventStatuses.Completed);
        vm.CancelledEvents = scopedEvents.Count(e => e.Status == EventStatuses.Cancelled);
        vm.FreeEvents = scopedEvents.Count(e => e.FeeSen == 0);
        vm.PaidEvents = scopedEvents.Count(e => e.FeeSen > 0);
        vm.TotalActiveCapacity = scopedEvents
            .Where(e => e.Status == EventStatuses.Published ||
                        e.Status == EventStatuses.RegistrationClosed ||
                        e.Status == EventStatuses.Ongoing)
            .Sum(e => e.Capacity);
        vm.ClosingSoonCount = scopedEvents.Count(e =>
            e.Status == EventStatuses.Published &&
            e.RegistrationDeadline > nowMYT &&
            e.RegistrationDeadline <= nowMYT.AddDays(7));
        vm.UnassignedTrainerCount = scopedEvents.Count(e =>
            (e.Status == EventStatuses.Draft || e.Status == EventStatuses.Published) &&
            string.IsNullOrWhiteSpace(e.TrainerID));

        if (role == "Administrator" || role == "Organiser")
        {
            vm.StatusCounts = EventStatuses.All
                .Select(s => new DashboardCountItem(
                    s,
                    EventStatuses.DisplayName(s),
                    scopedEvents.Count(e => e.Status == s),
                    EventStatuses.BadgeClass(s),
                    GetStatusBarClass(s)))
                .ToList();

            vm.UpcomingEvents = scopedEvents
                .Where(e => e.Status == EventStatuses.Published ||
                            e.Status == EventStatuses.RegistrationClosed ||
                            e.Status == EventStatuses.Ongoing)
                .OrderBy(e => e.RegistrationDeadline)
                .Take(6)
                .ToList();

            var historyQuery = _context.EventStatusHistories
                .Include(h => h.Event)
                .Include(h => h.ChangedBy)
                .AsNoTracking();

            if (role == "Organiser")
            {
                historyQuery = historyQuery.Where(h => h.Event != null && h.Event.OrganiserID == userId);
            }

            vm.RecentHistories = await historyQuery
                .OrderByDescending(h => h.ChangedAt)
                .Take(8)
                .ToListAsync();

            if (vm.UnassignedTrainerCount > 0)
            {
                vm.AttentionItems.Add(new DashboardAlertItem(
                    $"{vm.UnassignedTrainerCount} active/draft {(vm.UnassignedTrainerCount == 1 ? "event has" : "events have")} no trainer assigned yet.",
                    "Review Events",
                    Url.Action("Index", "Events") ?? "/Events",
                    "alert-warning"));
            }

            if (vm.DraftEvents > 0)
            {
                vm.AttentionItems.Add(new DashboardAlertItem(
                    $"{vm.DraftEvents} draft {(vm.DraftEvents == 1 ? "event is" : "events are")} waiting to be published.",
                    "View Drafts",
                    Url.Action("Index", "Events", new { status = EventStatuses.Draft }) ?? "/Events?status=Draft",
                    "alert-info"));
            }
        }

        if (role == "Administrator")
        {
            vm.TotalUsers = await _userManager.Users.CountAsync();
            vm.ActiveUsers = await _userManager.Users.CountAsync(u => u.IsActive);
            vm.InactiveUsers = vm.TotalUsers - vm.ActiveUsers;

            var roleMeta = new (string Name, string Badge, string Bar)[]
            {
                ("Administrator", "bg-primary-subtle text-primary", "bg-primary"),
                ("Organiser", "bg-info-subtle text-info-emphasis", "bg-info"),
                ("Trainer", "bg-warning-subtle text-warning-emphasis", "bg-warning"),
                ("Participant", "bg-success-subtle text-success", "bg-success")
            };

            foreach (var r in roleMeta)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(r.Name);
                var activeInRole = usersInRole.Count(u => u.IsActive);
                vm.RoleCounts.Add(new DashboardCountItem(
                    r.Name,
                    r.Name,
                    usersInRole.Count,
                    r.Badge,
                    r.Bar,
                    $"{activeInRole} active"));
            }

            if (vm.InactiveUsers > 0)
            {
                vm.AttentionItems.Add(new DashboardAlertItem(
                    $"{vm.InactiveUsers} user {(vm.InactiveUsers == 1 ? "account is" : "accounts are")} currently deactivated.",
                    "Manage Users",
                    Url.Action("Index", "Users") ?? "/Users",
                    "alert-secondary"));
            }
        }
        else if (role == "Trainer")
        {
            vm.UpcomingSessions = await _context.EventSessions
                .Include(s => s.Event)
                .AsNoTracking()
                .Where(s => s.Event != null &&
                            s.Event.TrainerID == userId &&
                            s.Event.Status != EventStatuses.Cancelled &&
                            s.EndsAt >= nowMYT)
                .OrderBy(s => s.StartsAt)
                .Take(8)
                .ToListAsync();
        }
        else if (role == "Participant")
        {
            vm.UpcomingEvents = scopedEvents
                .OrderBy(e => e.StartsAt ?? e.RegistrationDeadline)
                .Take(6)
                .ToList();
        }

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task<int> AutoCloseExpiredEventsAsync()
    {
        var nowMYT = EventTime.NowMYT;
        var expired = await _context.Events
            .Where(e => e.Status == EventStatuses.Published && e.RegistrationDeadline <= nowMYT)
            .ToListAsync();

        if (expired.Count == 0)
            return 0;

        foreach (var ev in expired)
        {
            ev.Status = EventStatuses.RegistrationClosed;
            _context.EventStatusHistories.Add(new EventStatusHistory
            {
                EventID = ev.EventID,
                FromStatus = EventStatuses.Published,
                ToStatus = EventStatuses.RegistrationClosed,
                ChangedByID = null,
                ChangedAt = DateTime.UtcNow,
                Remarks = "Automatically closed after registration deadline."
            });
        }

        await _context.SaveChangesAsync();
        return expired.Count;
    }

    private static string GetStatusBarClass(string status) => status switch
    {
        EventStatuses.Published => "bg-success",
        EventStatuses.RegistrationClosed => "bg-warning",
        EventStatuses.Ongoing => "bg-primary",
        EventStatuses.Completed => "bg-info",
        EventStatuses.Cancelled => "bg-danger",
        _ => "bg-secondary"
    };
}