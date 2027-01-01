using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;
using NexScholar.Web.Models;

namespace NexScholar.Web.Controllers;

[Authorize]
public class EventsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public EventsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Events
    public async Task<IActionResult> Index(string? search = null, string? status = null)
    {
        await AutoCloseExpiredEventsAsync();

        var query = _context.Events
            .Include(e => e.Organiser)
            .Include(e => e.Trainer)
            .Include(e => e.Sessions)
            .AsQueryable();

        var userId = _userManager.GetUserId(User);

        if (User.IsInRole("Organiser"))
        {
            query = query.Where(e => e.OrganiserID == userId);
        }
        else if (User.IsInRole("Trainer"))
        {
            query = query.Where(e => e.TrainerID == userId);
        }
        else if (User.IsInRole("Participant"))
        {
            query = query.Where(e => e.Status != EventStatuses.Draft);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e =>
                e.Title.Contains(term) ||
                (e.Description != null && e.Description.Contains(term)) ||
                e.Sessions.Any(s => s.Venue != null && s.Venue.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && EventStatuses.All.Contains(status))
        {
            query = query.Where(e => e.Status == status);
        }

        var events = await query
            .OrderByDescending(e => e.Sessions.Min(s => (DateTime?)s.StartsAt) ?? e.CreatedAt)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.SelectedStatus = status;
        ViewBag.AllowedStatuses = User.IsInRole("Participant")
            ? EventStatuses.All.Where(s => s != EventStatuses.Draft).ToArray()
            : EventStatuses.All;

        return View(events);
    }

    // GET: /Events/Details/5
    public async Task<IActionResult> Details(int id)
    {
        await AutoCloseExpiredEventsAsync();

        var ev = await _context.Events
            .Include(e => e.Organiser)
            .Include(e => e.Trainer)
            .Include(e => e.Sessions.OrderBy(s => s.StartsAt))
            .Include(e => e.StatusHistories.OrderByDescending(h => h.ChangedAt))
                .ThenInclude(h => h.ChangedBy)
            .FirstOrDefaultAsync(e => e.EventID == id);

        if (ev == null)
            return NotFound();

        var userId = _userManager.GetUserId(User);
        if (User.IsInRole("Organiser") && ev.OrganiserID != userId)
            return Forbid();
        if (User.IsInRole("Trainer") && ev.TrainerID != userId)
            return Forbid();
        if (User.IsInRole("Participant") && ev.Status == EventStatuses.Draft)
            return Forbid();

        return View(ev);
    }

    // GET: /Events/Create
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Create()
    {
        await PopulateTrainersAsync();
        var defaultDay = EventTime.NowMYT.Date.AddDays(7);

        return View(new EventFormViewModel
        {
            RegistrationDeadline = defaultDay.AddDays(-2).AddHours(23).AddMinutes(59),
            Capacity = 30,
            FeeRM = 0m,
            InitialStatus = EventStatuses.Draft,
            Sessions =
            [
                new EventSessionInput
                {
                    SessionTitle = "Day 1 – Main Workshop",
                    StartsAt = defaultDay.AddHours(9),
                    EndsAt = defaultDay.AddHours(12),
                    DeliveryMode = DeliveryModes.Physical
                }
            ]
        });
    }

    // POST: /Events/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        var userId = _userManager.GetUserId(User) ?? string.Empty;
        var initialStatus = model.InitialStatus == EventStatuses.Published
            ? EventStatuses.Published
            : EventStatuses.Draft;

        if (!ModelState.IsValid)
        {
            await PopulateTrainersAsync(model.TrainerID);
            return View(model);
        }

        var ev = new Event
        {
            OrganiserID = userId,
            TrainerID = string.IsNullOrWhiteSpace(model.TrainerID) ? null : model.TrainerID,
            Title = model.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            FeeSen = (int)Math.Round(model.FeeRM * 100m),
            Currency = "MYR",
            Capacity = model.Capacity,
            RegistrationDeadline = model.RegistrationDeadline,
            Status = initialStatus,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var s in model.Sessions.OrderBy(s => s.StartsAt))
        {
            ev.Sessions.Add(new EventSession
            {
                SessionTitle = string.IsNullOrWhiteSpace(s.SessionTitle) ? null : s.SessionTitle.Trim(),
                StartsAt = s.StartsAt,
                EndsAt = s.EndsAt,
                DeliveryMode = s.DeliveryMode,
                Venue = s.DeliveryMode == DeliveryModes.Physical ? s.Venue?.Trim() : null,
                MeetingLink = s.DeliveryMode == DeliveryModes.Online ? s.MeetingLink?.Trim() : null
            });
        }

        ev.StatusHistories.Add(new EventStatusHistory
        {
            FromStatus = null,
            ToStatus = initialStatus,
            ChangedByID = userId,
            ChangedAt = DateTime.UtcNow,
            Remarks = initialStatus == EventStatuses.Published
                ? "Event created and published immediately."
                : "Event created as draft."
        });

        _context.Events.Add(ev);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Event \"{ev.Title}\" created ({EventStatuses.DisplayName(ev.Status)}).";
        return RedirectToAction(nameof(Details), new { id = ev.EventID });
    }

    // GET: /Events/Edit/5
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Edit(int id)
    {
        var ev = await _context.Events
            .Include(e => e.Sessions.OrderBy(s => s.StartsAt))
            .FirstOrDefaultAsync(e => e.EventID == id);

        if (ev == null)
            return NotFound();

        if (User.IsInRole("Organiser") && ev.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        if (ev.Status == EventStatuses.Completed || ev.Status == EventStatuses.Cancelled)
        {
            TempData["Error"] = $"{EventStatuses.DisplayName(ev.Status)} events are locked and cannot be edited.";
            return RedirectToAction(nameof(Details), new { id = ev.EventID });
        }

        await PopulateTrainersAsync(ev.TrainerID);

        var vm = new EventFormViewModel
        {
            EventID = ev.EventID,
            Title = ev.Title,
            Description = ev.Description,
            FeeRM = ev.FeeRM,
            Capacity = ev.Capacity,
            RegistrationDeadline = ev.RegistrationDeadline,
            TrainerID = ev.TrainerID,
            CurrentStatus = ev.Status,
            RowVersionBase64 = ev.RowVersion != null ? Convert.ToBase64String(ev.RowVersion) : null,
            Sessions = ev.Sessions.Select(s => new EventSessionInput
            {
                SessionID = s.SessionID,
                SessionTitle = s.SessionTitle,
                StartsAt = s.StartsAt,
                EndsAt = s.EndsAt,
                DeliveryMode = s.DeliveryMode,
                Venue = s.Venue,
                MeetingLink = s.MeetingLink
            }).ToList()
        };

        return View(vm);
    }

    // POST: /Events/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Edit(int id, EventFormViewModel model)
    {
        if (id != model.EventID)
            return BadRequest();

        var existing = await _context.Events
            .Include(e => e.Sessions)
            .FirstOrDefaultAsync(e => e.EventID == id);

        if (existing == null)
            return NotFound();

        if (User.IsInRole("Organiser") && existing.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        if (existing.Status == EventStatuses.Completed || existing.Status == EventStatuses.Cancelled)
        {
            TempData["Error"] = $"{EventStatuses.DisplayName(existing.Status)} events are locked and cannot be edited.";
            return RedirectToAction(nameof(Details), new { id = existing.EventID });
        }

        model.CurrentStatus = existing.Status;

        if (!ModelState.IsValid)
        {
            await PopulateTrainersAsync(model.TrainerID);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.RowVersionBase64))
        {
            try
            {
                _context.Entry(existing).Property(e => e.RowVersion).OriginalValue =
                    Convert.FromBase64String(model.RowVersionBase64);
            }
            catch (FormatException)
            {
                // Ignore malformed token
            }
        }

        existing.Title = model.Title.Trim();
        existing.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        existing.FeeSen = (int)Math.Round(model.FeeRM * 100m);
        existing.Capacity = model.Capacity;
        existing.RegistrationDeadline = model.RegistrationDeadline;
        existing.TrainerID = string.IsNullOrWhiteSpace(model.TrainerID) ? null : model.TrainerID;

        // Sync sessions in place so existing SessionIDs are preserved
        var incomingIds = model.Sessions
            .Where(s => s.SessionID > 0)
            .Select(s => s.SessionID)
            .ToHashSet();

        var toRemove = existing.Sessions
            .Where(s => !incomingIds.Contains(s.SessionID))
            .ToList();

        _context.EventSessions.RemoveRange(toRemove);

        foreach (var s in model.Sessions)
        {
            var venue = s.DeliveryMode == DeliveryModes.Physical ? s.Venue?.Trim() : null;
            var link = s.DeliveryMode == DeliveryModes.Online ? s.MeetingLink?.Trim() : null;
            var label = string.IsNullOrWhiteSpace(s.SessionTitle) ? null : s.SessionTitle.Trim();

            if (s.SessionID > 0)
            {
                var target = existing.Sessions.FirstOrDefault(x => x.SessionID == s.SessionID);
                if (target != null)
                {
                    target.SessionTitle = label;
                    target.StartsAt = s.StartsAt;
                    target.EndsAt = s.EndsAt;
                    target.DeliveryMode = s.DeliveryMode;
                    target.Venue = venue;
                    target.MeetingLink = link;
                    continue;
                }
            }

            existing.Sessions.Add(new EventSession
            {
                SessionTitle = label,
                StartsAt = s.StartsAt,
                EndsAt = s.EndsAt,
                DeliveryMode = s.DeliveryMode,
                Venue = venue,
                MeetingLink = link
            });
        }

        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Changes to \"{existing.Title}\" saved.";
            return RedirectToAction(nameof(Details), new { id = existing.EventID });
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This event was updated by someone else. Please reload and try again.";
            return RedirectToAction(nameof(Edit), new { id = existing.EventID });
        }
    }

    // POST: /Events/ChangeStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> ChangeStatus(int id, string toStatus, string? remarks)
    {
        var ev = await _context.Events.FindAsync(id);
        if (ev == null)
            return NotFound();

        if (User.IsInRole("Organiser") && ev.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        var allowed = EventStatuses.GetAllowedTransitions(ev.Status);
        var transition = allowed.FirstOrDefault(t => t.ToStatus == toStatus);
        if (transition == null)
        {
            TempData["Error"] = $"Cannot transition from {EventStatuses.DisplayName(ev.Status)} to {EventStatuses.DisplayName(toStatus)}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (transition.RequiresRemarks && string.IsNullOrWhiteSpace(remarks))
        {
            TempData["Error"] = $"Please provide a reason before changing status to {EventStatuses.DisplayName(toStatus)}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var oldStatus = ev.Status;
        ev.Status = toStatus;

        _context.EventStatusHistories.Add(new EventStatusHistory
        {
            EventID = ev.EventID,
            FromStatus = oldStatus,
            ToStatus = toStatus,
            ChangedByID = _userManager.GetUserId(User),
            ChangedAt = DateTime.UtcNow,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
        });

        await _context.SaveChangesAsync();

        // Integration hook for Ida (Booking/Queue) & Alia (Payment/Refunds):
        // if (toStatus == EventStatuses.RegistrationClosed) -> refund remaining queued paid applicants
        // if (toStatus == EventStatuses.Cancelled) -> refund all paid bookings & send notifications

        TempData["Success"] = $"Status updated from {EventStatuses.DisplayName(oldStatus)} to {EventStatuses.DisplayName(toStatus)}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Events/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Delete(int id)
    {
        var ev = await _context.Events.FindAsync(id);
        if (ev == null)
            return NotFound();

        if (User.IsInRole("Organiser") && ev.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        if (ev.Status != EventStatuses.Draft)
        {
            TempData["Error"] = "Only Draft events can be deleted. Cancel published events instead so history and records are preserved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.Events.Remove(ev);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Draft event \"{ev.Title}\" deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task AutoCloseExpiredEventsAsync()
    {
        var nowMYT = EventTime.NowMYT;
        var expired = await _context.Events
            .Where(e => e.Status == EventStatuses.Published && e.RegistrationDeadline <= nowMYT)
            .ToListAsync();

        if (expired.Count == 0)
            return;

        foreach (var ev in expired)
        {
            ev.Status = EventStatuses.RegistrationClosed;
            _context.EventStatusHistories.Add(new EventStatusHistory
            {
                EventID = ev.EventID,
                FromStatus = EventStatuses.Published,
                ToStatus = EventStatuses.RegistrationClosed,
                ChangedByID = null, // System-triggered
                ChangedAt = DateTime.UtcNow,
                Remarks = "Automatically closed after registration deadline."
            });
        }

        await _context.SaveChangesAsync();
    }

    private async Task PopulateTrainersAsync(string? selectedTrainerId = null)
    {
        var trainers = await _userManager.GetUsersInRoleAsync("Trainer");
        ViewBag.Trainers = new SelectList(
            trainers.OrderBy(t => t.FullName),
            "Id",
            "FullName",
            selectedTrainerId);
    }
}