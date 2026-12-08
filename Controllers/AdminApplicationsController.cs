using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Models;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Admin")]
public class AdminApplicationsController(ApplicationDbContext db) : Controller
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
}