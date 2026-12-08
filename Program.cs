using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Data;
using WmBankingPortal.Services;

var builder = WebApplication.CreateBuilder(args);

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
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var roleName in new[] { "Customer", "Agent", "Admin" })
    {
        if (!await roles.RoleExistsAsync(roleName))
        {
            var result = await roles.CreateAsync(new IdentityRole(roleName));

            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not create the {roleName} role.");
        }
    }

var agent = await users.FindByEmailAsync("agent@example.test");

if (agent is not null && await users.IsEmailConfirmedAsync(agent))
{
    if (!await users.IsInRoleAsync(agent, "Agent"))
    {
        var result = await users.AddToRoleAsync(agent, "Agent");

        if (!result.Succeeded)
            throw new InvalidOperationException("Could not assign the Agent role.");
    }

    Console.WriteLine("Demo account has the Agent role.");
}

var admin = await users.FindByEmailAsync("admin@example.test");

if (admin is not null && await users.IsEmailConfirmedAsync(admin))
{
    if (!await users.IsInRoleAsync(admin, "Admin"))
    {
        var result = await users.AddToRoleAsync(admin, "Admin");

        if (!result.Succeeded)
            throw new InvalidOperationException("Could not assign the Admin role.");
    }

    Console.WriteLine("Demo account has the Admin role.");
}

    var customer = await users.FindByEmailAsync("customer@example.test");

    if (customer is not null)
    {
        if (!await users.IsInRoleAsync(customer, "Customer"))
        {
            var result = await users.AddToRoleAsync(customer, "Customer");

            if (!result.Succeeded)
                throw new InvalidOperationException("Could not assign the Customer role.");
        }

        Console.WriteLine("Demo account has the Customer role.");
    }
    else
    {
        Console.WriteLine("Demo account not found. Check the email in Program.cs.");
    }
}

app.Run();
