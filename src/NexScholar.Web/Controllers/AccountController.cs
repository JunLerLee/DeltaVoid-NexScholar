using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Models;
using NexScholar.Web.Models.ViewModels;

namespace NexScholar.Web.Controllers;

// Manages user authentication, including login and logout.
public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    // Initializes the controller with the ASP.NET Core and Identity SignInManager service.
    public AccountController(
        SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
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

    // Validates the submitted login credentials and creates an authenticated session if they are correct.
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

        // Authenticate the user using ASP.NET Core Identity. Enable account lockout after repeated failed attempts.
        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Redirect only to a valid local application URL to prevent open redirect attacks.
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl)
                && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            // Redirect to the home page after successful login.
            return RedirectToAction("Index", "Home");
        }

        // Display a generic error without exposing sensitive account information.
        ModelState.AddModelError(
            string.Empty,
            "Login failed. Please check your credentials or try again later.");

        return View(model);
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