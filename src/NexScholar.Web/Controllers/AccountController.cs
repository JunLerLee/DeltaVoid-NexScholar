using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Models;
using NexScholar.Web.Models.ViewModels;
using NexScholar.Web.Data;
using NexScholar.Web.Security;

namespace NexScholar.Web.Controllers;

// Manages user authentication, registration, login, logout and access denied responses.
public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    // Initializes the controller with the services required for user authentication and registration.
    public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, AppDbContext context)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
    }

    // Displays the login page and preserves the original URL requested by the user before authentication.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        // Redirect users who are already authenticated.
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        var model = new LoginViewModel
        {
            ReturnUrl = returnUrl
        };

        return View(model);
    }

    // Validates submitted login credentials and displays error messages based on the account status.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        // Validate the submitted login form.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Authenticate the user and enable account lockout after repeated failed login attempts.
        var result = await _signInManager.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Redirect only to a valid local application URL to prevent open redirect attacks.
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            // Redirect to the home page after successful login.
            return RedirectToAction("Index", "Home");
        }

        // Determine whether the account is temporarily locked or administratively deactivated.
        if (result.IsLockedOut)
        {
            var user = await _userManager.FindByNameAsync(model.Email.Trim());

            // Display a specific error for administratively deactivated accounts.
            if (user?.LockoutEnd == DateTimeOffset.MaxValue)
            {
                ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact the administrator.");
            }
            else
            {
                // Display a temporary lockout error after repeated failed login attempts.
                ModelState.AddModelError(string.Empty, "Account temporarily locked. Please try again later.");
            }
        }
        else
        {
            // Display the same error for incorrect credentials and nonexistent accounts.
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
        }

        return View(model);
    }

    // Displays an access denied page when a user lacks the required permissions.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        // Return HTTP 403 to indicate that access is forbidden.
        Response.StatusCode = StatusCodes.Status403Forbidden;

        return View();
    }

    // Displays the participant registration page to unauthenticated users.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        // Redirect users who are already authenticated.
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    // Creates a new participant account, assigns the default Participant role and automatically signs in the user.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Prevent registration while already authenticated.
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        // Validate the submitted registration form.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Prevent public registration using reserved demo email addresses.
        if (DemoAccounts.IsReservedEmail(model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "This email address is reserved for a demo account.");
            return View(model);
        }

        // Initialize the new participant account.
        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = false,
            LockoutEnabled = true
        };

        // Start a transaction for account creation and role assignment.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Create the user and securely hash the password.
        var createResult = await _userManager.CreateAsync(user, model.Password);

        // Handle failed account creation.
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();

            foreach (var error in createResult.Errors)
            {
                if (error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail")
                {
                    ModelState.AddModelError(string.Empty, "Unable to register using this email address.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // Assign the Participant role to the new account.
        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Participant);

        // Cancel registration if role assignment fails.
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(string.Empty, "Registration could not be completed. Please try again later.");

            return View(model);
        }

        // Commit successful account creation and role assignment.
        await transaction.CommitAsync();

        // Automatically authenticate the newly registered participant.
        var signInResult = await _signInManager.PasswordSignInAsync(user, model.Password, isPersistent: false, lockoutOnFailure: false);

        // Display a success message and redirect to the home page after successful authentication.
        if (signInResult.Succeeded)
        {
            TempData["RegistrationSuccess"] = "Registration successful. Welcome to NexScholar!";

            return RedirectToAction("Index", "Home");
        }

        // Redirect to the login page if automatic authentication is unsuccessful.
        TempData["RegistrationSuccess"] = "Registration successful. Please log in to continue.";

        return RedirectToAction(nameof(Login));
    }

    // Signs out the authenticated user and redirects them to the home page.
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Remove the user's authentication session.
        await _signInManager.SignOutAsync();

        return RedirectToAction("Index", "Home");
    }
}