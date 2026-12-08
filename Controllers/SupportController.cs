using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Models;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Customer")]
public class SupportController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var tickets = await db.SupportTickets
            .Where(ticket => ticket.CustomerId == customerId)
            .OrderByDescending(ticket => ticket.Id)
            .ToListAsync();

ViewData["TicketReplies"] = await db.TicketReplies
    .Where(reply => reply.SupportTicket.CustomerId == customerId)
    .OrderBy(reply => reply.Id)
    .ToListAsync();

        return View(tickets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? subject, string? message)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (customerId is null)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 100 ||
            string.IsNullOrWhiteSpace(message) || message.Length > 2000)
        {
            TempData["TicketError"] = "Enter a subject and message within the limits.";
            return RedirectToAction(nameof(Index));
        }

        db.SupportTickets.Add(new SupportTicket
        {
            CustomerId = customerId,
            Subject = subject.Trim(),
            Message = message.Trim()
        });

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}