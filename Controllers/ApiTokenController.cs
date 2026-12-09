using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WmBankingPortal.Services;

namespace WmBankingPortal.Controllers;

// Token issuance requires an already authenticated browser account and an anti-forgery token.
[ApiController]
[Route("api/auth")]
[Authorize(AuthenticationSchemes = "Identity.Application", Roles = "Customer,Agent,Admin")]
public sealed class ApiTokenController(UserManager<IdentityUser> users, JwtTokenService jwt) : ControllerBase
{
    [HttpPost("token"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue()
    {
        Response.Headers.CacheControl = "no-store";
        if (!JwtTokenService.IsTransportAllowed(HttpContext)) return BadRequest("HTTPS is required.");
        var user = await users.GetUserAsync(User);
        if (user is null || !await users.IsEmailConfirmedAsync(user) || await users.IsLockedOutAsync(user))
            return Unauthorized();

        var roles = await users.GetRolesAsync(user);
        if (!roles.Any(role => role is "Customer" or "Agent" or "Admin"))
            return Forbid();
        var token = jwt.Issue(user.Id, await users.GetSecurityStampAsync(user), roles);
        return Ok(new { accessToken = token.Token, tokenType = "Bearer", expiresAtUtc = token.ExpiresAtUtc });
    }
}
