using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmBankingPortal.Data;
using WmBankingPortal.Models;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Customer")]
public class ProfileController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (customerId is null)
        {
            return Forbid();
        }

        var profile = await db.CustomerProfiles.FindAsync(customerId);
        return View(profile ?? new CustomerProfile());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string? displayName, string? city)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (customerId is null)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 80 ||
            string.IsNullOrWhiteSpace(city) || city.Length > 80)
        {
            ModelState.AddModelError("", "Enter a display name and city, each up to 80 characters.");
            return View(nameof(Index), new CustomerProfile
            {
                DisplayName = displayName ?? "",
                City = city ?? ""
            });
        }

        var profile = await db.CustomerProfiles.FindAsync(customerId);
        if (profile is null)
        {
            profile = new CustomerProfile { CustomerId = customerId };
            db.CustomerProfiles.Add(profile);
        }

        profile.DisplayName = displayName.Trim();
        profile.City = city.Trim();

        await db.SaveChangesAsync();
        TempData["ProfileMessage"] = "Profile saved.";
        return RedirectToAction(nameof(Index));
    }
}