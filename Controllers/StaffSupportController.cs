using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Models;
using WmBankingPortal.Services;

namespace WmBankingPortal.Controllers;

[Authorize(Roles = "Agent,Admin")]
public class StaffSupportController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var tickets = await db.SupportTickets
            .OrderByDescending(ticket => ticket.Id)
            .ToListAsync();

        return View(tickets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, string? status, DateTime? etaUtc)
    {
        if (!ModelState.IsValid || etaUtc is null ||
            status is not ("Open" or "In progress" or "Resolved"))
        {
            return BadRequest("Choose a status and enter an estimated response time in UTC.");
        }

        var ticket = await db.SupportTickets.FindAsync(id);
        if (ticket is null)
        {
            return NotFound();
        }

        ticket.Status = status;
        ticket.EstimatedResponseAtUtc = DateTime.SpecifyKind(etaUtc.Value, DateTimeKind.Utc);

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Reply(int id, string? message)
{
    if (string.IsNullOrWhiteSpace(message) || message.Length > 2000)
    {
        return BadRequest("Enter a reply of up to 2,000 characters.");
    }

    if (!await db.SupportTickets.AnyAsync(ticket => ticket.Id == id))
    {
        return NotFound();
    }

    db.TicketReplies.Add(new TicketReply
    {
        SupportTicketId = id,
        Message = message.Trim()
    });

    await db.SaveChangesAsync();
    return RedirectToAction(nameof(Index));
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Analyze(
    int id,
    [FromServices] BedrockTicketAssistant bedrock,
    [FromServices] RagAssistant rag,
    [FromServices] ILogger<StaffSupportController> logger,
    [FromServices] IConfiguration configuration,
    CancellationToken cancellationToken)
{
    var ticket = await db.SupportTickets.FindAsync(id);
    if (ticket is null)
    {
        return NotFound();
    }

    var text = $"{ticket.Subject} {ticket.Message}";
    var articles = BankingKnowledgeBase.FindRelevant(text);
    var firstArticle = articles.FirstOrDefault();

    var shortMessage = ticket.Message.Length <= 160
        ? ticket.Message
        : ticket.Message[..160] + "…";

    var negativeWords = new[] { "frustrated", "angry", "upset", "failed" };
    var positiveWords = new[] { "thanks", "helpful", "great" };

    ViewData["Summary"] = $"{ticket.Subject} — {shortMessage}";
    ViewData["Sentiment"] = negativeWords.Any(word =>
        text.Contains(word, StringComparison.OrdinalIgnoreCase))
        ? "Negative"
        : positiveWords.Any(word =>
            text.Contains(word, StringComparison.OrdinalIgnoreCase))
            ? "Positive"
            : "Neutral";

    ViewData["Draft"] = firstArticle is null
        ? "Thanks for contacting support. Could you tell us what happened?"
        : $"Thanks for contacting support. {firstArticle.Text}";

    ViewData["NextAction"] = firstArticle is null
        ? "Ask the customer for more detail."
        : $"Review {firstArticle.Id} and check whether its instructions fit the ticket.";

    ViewData["Articles"] = articles;
ViewData["AssistantProvider"] = "Local rules";

if (configuration["Assistant:Provider"] == "Rag")
{
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(TimeSpan.FromMinutes(3));
    try
    {
        var result = await rag.AnalyzeAsync(ticket.Subject, ticket.Message, timeout.Token);
        ViewData["Summary"] = result.Analysis.Summary;
        ViewData["Sentiment"] = result.Analysis.Sentiment;
        ViewData["Draft"] = result.Analysis.SuggestedResponse;
        ViewData["NextAction"] = result.Analysis.NextAction;
        ViewData["Articles"] = null;
        ViewData["RagSources"] = result.Sources;
        ViewData["AssistantProvider"] = "Local RAG · Ollama + Qdrant (cosine similarity)";
    }
    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
    {
        logger.LogWarning("Local RAG unavailable: {ErrorType}", ex.GetType().Name);
        ViewData["AssistantProvider"] = "Local rules — RAG unavailable";
    }
}
else if (configuration["Assistant:Provider"] == "Bedrock")
{
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(TimeSpan.FromMinutes(3));

    try
    {
        var sources = await rag.RetrieveAsync(ticket.Subject, ticket.Message, timeout.Token);
        var result = await bedrock.AnalyzeAsync(
            ticket.Subject, ticket.Message, sources, timeout.Token);

        ViewData["Summary"] = result.Summary;
        ViewData["Sentiment"] = result.Sentiment;
        ViewData["Draft"] = result.SuggestedResponse;
        ViewData["NextAction"] = result.NextAction;
        ViewData["Articles"] = null;
        ViewData["RagSources"] = sources;
        ViewData["AssistantProvider"] = "Amazon Bedrock + Qdrant (cosine similarity)";
    }
    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
    {
        logger.LogWarning("Bedrock RAG unavailable: {ErrorType}", ex.GetType().Name);
        ViewData["AssistantProvider"] = "Local rules — Bedrock unavailable";
    }
}
    return View(ticket);
}

}