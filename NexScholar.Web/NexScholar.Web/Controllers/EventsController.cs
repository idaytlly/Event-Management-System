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
    public async Task<IActionResult> Index()
    {
        var query = _context.Events
            .Include(e => e.Organiser)
            .Include(e => e.Trainer)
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
            query = query.Where(e => e.Status == "Published");
        }

        var events = await query
            .OrderByDescending(e => e.EventDate)
            .ToListAsync();

        return View(events);
    }

    // GET: /Events/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var ev = await _context.Events
            .Include(e => e.Organiser)
            .Include(e => e.Trainer)
            .FirstOrDefaultAsync(e => e.EventID == id);

        if (ev == null)
            return NotFound();

        return View(ev);
    }

    // GET: /Events/Create
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Create()
    {
        await PopulateTrainersAsync();
        return View(new Event
        {
            EventDate = DateTime.Today.AddDays(7),
            RegistrationDeadline = DateTime.Today.AddDays(5).AddHours(23).AddMinutes(59),
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Capacity = 50,
            Currency = "MYR",
            Status = "Draft"
        });
    }

    // POST: /Events/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Create(Event model, decimal feeRM = 0)
    {
        model.OrganiserID = _userManager.GetUserId(User) ?? string.Empty;
        model.FeeSen = (int)Math.Round(feeRM * 100m);

        ModelState.Remove(nameof(Event.OrganiserID));

        if (!ModelState.IsValid)
        {
            await PopulateTrainersAsync(model.TrainerID);
            return View(model);
        }

        _context.Events.Add(model);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: /Events/Edit/5
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Edit(int id)
    {
        var ev = await _context.Events.FindAsync(id);
        if (ev == null)
            return NotFound();

        if (User.IsInRole("Organiser") && ev.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        await PopulateTrainersAsync(ev.TrainerID);
        return View(ev);
    }

    // POST: /Events/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrator,Organiser")]
    public async Task<IActionResult> Edit(int id, Event model, decimal feeRM = 0)
    {
        if (id != model.EventID)
            return BadRequest();

        var existing = await _context.Events.FindAsync(id);
        if (existing == null)
            return NotFound();

        if (User.IsInRole("Organiser") && existing.OrganiserID != _userManager.GetUserId(User))
            return Forbid();

        existing.Title = model.Title;
        existing.Description = model.Description;
        existing.EventDate = model.EventDate;
        existing.StartTime = model.StartTime;
        existing.EndTime = model.EndTime;
        existing.Venue = model.Venue;
        existing.MeetingLink = model.MeetingLink;
        existing.FeeSen = (int)Math.Round(feeRM * 100m);
        existing.Capacity = model.Capacity;
        existing.RegistrationDeadline = model.RegistrationDeadline;
        existing.Status = model.Status;
        existing.TrainerID = string.IsNullOrWhiteSpace(model.TrainerID) ? null : model.TrainerID;

        ModelState.Remove(nameof(Event.OrganiserID));

        if (!ModelState.IsValid)
        {
            await PopulateTrainersAsync(model.TrainerID);
            return View(existing);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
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

        _context.Events.Remove(ev);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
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