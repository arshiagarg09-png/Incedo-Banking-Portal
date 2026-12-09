using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace WmBankingPortal.Services;

// A fresh signing key is created for each run of the local demo. Tokens expire after 15 minutes.
public sealed class JwtTokenService : IDisposable
{
    public const string Issuer = "IncedoBankingPortal";
    public const string Audience = "IncedoBankingApi";
    public const string RoleClaim = "role";
    public const string StampClaim = "stamp";

    private readonly RSA rsa = RSA.Create(2048);
    private readonly RsaSecurityKey key;

    public JwtTokenService() => key = new RsaSecurityKey(rsa);

    public (string Token, DateTime ExpiresAtUtc) Issue(string userId, string stamp, IEnumerable<string> roles)
    {
        var expires = DateTime.UtcNow.AddMinutes(15);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new(StampClaim, HashStamp(stamp))
        };
        claims.AddRange(roles.Select(role => new Claim(RoleClaim, role)));
        var token = new JwtSecurityToken(Issuer, Audience, claims,
            notBefore: DateTime.UtcNow, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    // Demo bearer tokens may travel over HTTP only on the local development loopback.
    public static bool IsTransportAllowed(HttpContext context) =>
        context.Request.IsHttps ||
        (context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() &&
         context.Connection.RemoteIpAddress is { } address &&
         System.Net.IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address));

    public static string HashStamp(string stamp) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(stamp)));

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = key,
        ValidateIssuerSigningKey = true,
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        RequireSignedTokens = true,
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        NameClaimType = JwtRegisteredClaimNames.Sub,
        RoleClaimType = RoleClaim,
        ClockSkew = TimeSpan.FromSeconds(15)
    };

    public void Dispose() => rsa.Dispose();
}
