using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using WmBankingPortal.Data;

namespace WmBankingPortal.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    IEmailSender emailSender,
    ApplicationDbContext db,
    IWebHostEnvironment environment) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public string ReturnUrl { get; private set; } = "/";

    public sealed class InputModel
    {
        [Required, EmailAddress, StringLength(254)]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), StringLength(128, MinimumLength = 6)]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Display(Name = "Confirm password"), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet(string? returnUrl = null) =>
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        OnGet(returnUrl);
        if (!ModelState.IsValid) return Page();

        var email = Input.Email.Trim();
        var reservedStaff = DemoAccounts.IsReservedStaff(email);
        if (reservedStaff && !environment.IsDevelopment())
        {
            ModelState.AddModelError("", "This email is reserved for a local demo staff account.");
            return Page();
        }

        var user = new IdentityUser { UserName = email, Email = email };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var created = await users.CreateAsync(user, Input.Password);
        if (!created.Succeeded) return Errors(created);

        // Staff roles are assigned only through the local demo startup setup.
        if (!reservedStaff)
        {
            var assigned = await users.AddToRoleAsync(user, "Customer");
            if (!assigned.Succeeded) return Errors(assigned);
        }
        await transaction.CommitAsync();

        if (users.Options.SignIn.RequireConfirmedAccount)
        {
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(
                await users.GenerateEmailConfirmationTokenAsync(user)));
            var callback = Url.Page("/Account/ConfirmEmail", null,
                new { area = "Identity", userId = user.Id, code, returnUrl = ReturnUrl }, Request.Scheme)!;
            await emailSender.SendEmailAsync(email, "Confirm your account",
                $"Confirm your account by <a href='{HtmlEncoder.Default.Encode(callback)}'>clicking here</a>.");
            return RedirectToPage("./RegisterConfirmation", new { email, returnUrl = ReturnUrl });
        }

        await signIn.SignInAsync(user, false);
        return LocalRedirect(ReturnUrl);
    }

    private IActionResult Errors(IdentityResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return Page();
    }
}