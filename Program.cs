using WmBankingPortal;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Services;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment() && builder.Configuration["DataProtection:KeyDirectory"] is { Length: > 0 } keyDirectory)
{
    var keys = builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
    if (OperatingSystem.IsWindows()) keys.ProtectKeysWithDpapi();
}

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

builder.Services.AddSingleton<IKycStorage>(services =>
    builder.Configuration["Kyc:Provider"] switch
    {
        "S3" => new S3KycStorage(builder.Configuration),
        "Local" or null => new LocalKycStorage(
            services.GetRequiredService<IWebHostEnvironment>()),
        _ => throw new InvalidOperationException("Kyc:Provider must be Local or S3.")
    });
builder.Services.AddSingleton<BedrockTicketAssistant>();
builder.Services.AddHttpClient("Ollama", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Rag:OllamaUrl"] ?? "http://127.0.0.1:11434/");
    client.Timeout = TimeSpan.FromMinutes(3);
});
builder.Services.AddHttpClient("Qdrant", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Rag:QdrantUrl"] ?? "http://127.0.0.1:6333/");
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddSingleton<RagAssistant>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtTokenService>((options, jwt) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = jwt.ValidationParameters();
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (!JwtTokenService.IsTransportAllowed(context.HttpContext))
                    context.Fail("HTTPS is required.");
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var stamp = context.Principal?.FindFirst(JwtTokenService.StampClaim)?.Value;
                var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
                var user = userId is null ? null : await users.FindByIdAsync(userId);
                if (user is null || !await users.IsEmailConfirmedAsync(user) ||
                    await users.IsLockedOutAsync(user) ||
                    !string.Equals(stamp, JwtTokenService.HashStamp(await users.GetSecurityStampAsync(user)),
                        StringComparison.Ordinal))
                {
                    context.Fail("The sign-in is no longer valid.");
                    return;
                }
                var currentRoles = await users.GetRolesAsync(user);
                var tokenRoles = context.Principal!.FindAll(JwtTokenService.RoleClaim)
                    .Select(claim => claim.Value).ToHashSet(StringComparer.Ordinal);
                if (!tokenRoles.SetEquals(currentRoles))
                    context.Fail("Account permissions have changed.");
            }
        };
    });
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    foreach (var role in new[] { "Customer", "Agent", "Admin" })
    {
        if (!await roles.RoleExistsAsync(role))
            RequireSuccess(await roles.CreateAsync(new IdentityRole(role)));
    }

    // Accounts registered before automatic role assignment are supported as well.
    foreach (var user in await users.Users.Where(user => user.EmailConfirmed).ToListAsync())
    {
        if (!DemoAccounts.IsReservedStaff(user.Email) && (await users.GetRolesAsync(user)).Count == 0)
            RequireSuccess(await users.AddToRoleAsync(user, "Customer"));
    }

    if (app.Environment.IsDevelopment())
    {
        foreach (var (email, role) in new[] { (DemoAccounts.AgentEmail, "Agent"), (DemoAccounts.AdminEmail, "Admin") })
        {
            var staff = await users.FindByEmailAsync(email);
            if (staff is not null && await users.IsEmailConfirmedAsync(staff) && !await users.IsInRoleAsync(staff, role))
            {
                RequireSuccess(await users.AddToRoleAsync(staff, role));
            }
        }
    }
}

app.Run();

static void RequireSuccess(IdentityResult result)
{
    if (!result.Succeeded)
        throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
}
