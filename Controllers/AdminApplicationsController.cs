using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Models;
using WmBankingPortal.Services;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Admin")]
public class AdminApplicationsController(ApplicationDbContext db, IKycStorage storage) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var applications = await db.BankingApplications
            .Where(application => application.Status == "Submitted")
            .OrderBy(application => application.Id)
            .ToListAsync();

        return View(applications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, string? decision)
    {
        if (decision != "Approved" && decision != "Rejected")
        {
            return BadRequest("Choose Approve or Reject.");
        }

await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.BankingApplications
            .Where(application => application.Id == id && application.Status == "Submitted")
            .ExecuteUpdateAsync(update => update.SetProperty(
                application => application.Status, decision));

        if (changed == 0)
        {
            return Conflict("This application is no longer waiting for a decision.");
        }

var customerId = await db.BankingApplications
    .Where(application => application.Id == id)
    .Select(application => application.CustomerId)
    .SingleAsync();

db.DecisionNotifications.Add(new DecisionNotification
{
    ApplicationId = id,
    CustomerId = customerId,
    Decision = decision
});

await db.SaveChangesAsync();
await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

[HttpGet]
public async Task<IActionResult> Review(int id)
{
    var application = await db.BankingApplications.SingleOrDefaultAsync(
        item => item.Id == id && item.Status == "Submitted");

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
    var awaitingReview = await db.BankingApplications.AnyAsync(
        item => item.Id == id && item.Status == "Submitted");

    if (!awaitingReview || fileName is null ||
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

    return File(bytes, "application/octet-stream", $"application-{id}-kyc-document.png");
}

}