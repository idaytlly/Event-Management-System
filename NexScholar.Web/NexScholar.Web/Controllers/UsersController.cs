using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Models;

namespace NexScholar.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private static readonly string[] AllowedRoles = ["Administrator", "Organiser", "Trainer", "Participant"];

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: /Users
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

        var list = new List<UserListItemViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            list.Add(new UserListItemViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "Participant",
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            });
        }

        ViewBag.Roles = AllowedRoles;
        return View(list);
    }

    // POST: /Users/UpdateRole
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(string id, string role)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(role) || !AllowedRoles.Contains(role))
            return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound();

        if (user.Id == _userManager.GetUserId(User) && role != "Administrator")
        {
            TempData["Error"] = "You cannot remove your own Administrator role.";
            return RedirectToAction(nameof(Index));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count == 1 && currentRoles[0] == role)
            return RedirectToAction(nameof(Index));

        if (currentRoles.Any())
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                TempData["Error"] = "Failed to update user role. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, role);
        if (!addResult.Succeeded)
        {
            TempData["Error"] = "Failed to assign the new role. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        await _userManager.UpdateSecurityStampAsync(user);

        var displayName = string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? "user") : user.FullName;
        TempData["Success"] = $"Updated {displayName}'s role to {role}.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Users/ToggleActive
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound();

        // Prevent admin from locking themselves out
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            TempData["Error"] = "Failed to update account status. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        var displayName = string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? "user") : user.FullName;
        TempData["Success"] = user.IsActive
            ? $"Reactivated {displayName}'s account."
            : $"Deactivated {displayName}'s account.";
        return RedirectToAction(nameof(Index));
    }
}