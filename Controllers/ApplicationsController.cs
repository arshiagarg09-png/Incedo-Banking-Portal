using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Models;
using WmBankingPortal.Services;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Customer")]
public class ApplicationsController(ApplicationDbContext db, IKycStorage storage) : Controller
{
    public async Task<IActionResult> Index()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var applications = await db.BankingApplications
            .Where(application => application.CustomerId == customerId)
            .OrderByDescending(application => application.Id)
            .ToListAsync();

ViewData["DecisionNotifications"] = await db.DecisionNotifications
    .Where(notification => notification.CustomerId == customerId)
    .OrderByDescending(notification => notification.Id)
    .ToListAsync();

        return View(applications);
    }

[HttpGet]
public async Task<IActionResult> Details(int id)
{
    var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (customerId is null)
    {
        return Forbid();
    }

    var application = await db.BankingApplications.SingleOrDefaultAsync(
        item => item.Id == id && item.CustomerId == customerId);

    if (application is null)
    {
        return NotFound();
    }

ViewData["KycFiles"] = await storage.ListAsync(id);

    return View(application);
}


[HttpGet]
public async Task<IActionResult> DownloadKyc(int id, string? fileName)
{
    var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (customerId is null)
    {
        return Forbid();
    }

    var ownsApplication = await db.BankingApplications.AnyAsync(
        item => item.Id == id && item.CustomerId == customerId);

    if (!ownsApplication || fileName is null ||
        !fileName.EndsWith(".png", StringComparison.Ordinal) ||
        !Guid.TryParseExact(fileName[..^4], "N", out var fileId))
    {
        return NotFound();
    }

    var bytes = await storage.ReadAsync(id, fileId);
if (bytes is null)
{
    return NotFound();
}

return File(bytes, "application/octet-stream", "kyc-document.png");
}

[HttpPost]
[ValidateAntiForgeryToken]
[RequestSizeLimit(6 * 1024 * 1024)]
public async Task<IActionResult> UploadKyc(int id, IFormFile? document)
{
    var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (customerId is null)
    {
        return Forbid();
    }

    var application = await db.BankingApplications.SingleOrDefaultAsync(
        item => item.Id == id && item.CustomerId == customerId);

    if (application is null)
    {
        return NotFound();
    }

    if (document is null || document.Length == 0 ||
        document.Length > 5 * 1024 * 1024 ||
        !string.Equals(Path.GetExtension(document.FileName), ".png",
            StringComparison.OrdinalIgnoreCase))
    {
        TempData["UploadMessage"] = "Choose a PNG file up to 5 MB.";
        return RedirectToAction(nameof(Details), new { id });
    }

    using var buffer = new MemoryStream();
    await document.CopyToAsync(buffer);
    var bytes = buffer.ToArray();
    byte[] pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    if (!bytes.AsSpan().StartsWith(pngSignature))
    {
        TempData["UploadMessage"] = "This file does not look like a PNG.";
        return RedirectToAction(nameof(Details), new { id });
    }

    await storage.SaveAsync(id, Guid.NewGuid(), bytes);

    TempData["UploadMessage"] = "Demo document uploaded.";
    return RedirectToAction(nameof(Details), new { id });
}

[HttpPost]
[ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(string? product)
    {
        if (product != "Savings account" && product != "Credit card")
        {
            return BadRequest("Please choose a valid product.");
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (customerId is null)
        {
            return Forbid();
        }

        db.BankingApplications.Add(new BankingApplication
        {
            CustomerId = customerId,
            Product = product
        });

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}