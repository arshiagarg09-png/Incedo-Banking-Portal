using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Services;

namespace WmBankingPortal.Controllers;

[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BankingApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
        roles = User.FindAll(JwtTokenService.RoleClaim).Select(claim => claim.Value)
    });

    [HttpGet("applications")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Applications(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (userId is null) return Unauthorized();
        var records = await db.BankingApplications.AsNoTracking()
            .Where(application => application.CustomerId == userId)
            .OrderByDescending(application => application.Id)
            .Select(application => new { application.Id, application.Product, application.Status, application.SubmittedAtUtc })
            .ToListAsync(cancellationToken);
        return Ok(records);
    }

    [HttpGet("support/tickets")]
    [Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> Tickets(CancellationToken cancellationToken)
    {
        var records = await db.SupportTickets.AsNoTracking().OrderByDescending(ticket => ticket.Id)
            .Select(ticket => new { ticket.Id, ticket.Subject, ticket.Status, ticket.EstimatedResponseAtUtc })
            .ToListAsync(cancellationToken);
        return Ok(records);
    }
}
