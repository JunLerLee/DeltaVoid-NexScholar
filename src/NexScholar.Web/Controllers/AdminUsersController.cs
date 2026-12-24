using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;
using NexScholar.Web.Models;
using NexScholar.Web.Models.ViewModels;
using NexScholar.Web.Security;

namespace NexScholar.Web.Controllers;

// Manages user accounts, role assignments and account activation for administrators.
[Authorize(Roles = AppRoles.Administrator)]
public class AdminUsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    // Initializes the controller with the Identity user manager and database context.
    public AdminUsersController(UserManager<ApplicationUser> userManager, AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    // Displays all user accounts and supports searching by full name or email address.
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _userManager.Users.AsNoTracking();

        // Filter user records based on the search keyword.
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(u => u.FullName.Contains(search) || (u.Email != null && u.Email.Contains(search)));
        }

        var users = await query.OrderBy(u => u.FullName).ToListAsync();
        var currentUserId = _userManager.GetUserId(User);
        var model = new List<AdminUserRowViewModel>();

        // Retrieve each user's role and account status.
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            model.Add(new AdminUserRowViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = string.Join(", ", roles),
                IsDisabled = IsDisabled(user),
                IsTemporarilyLocked = !IsDisabled(user) && user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow,
                IsCurrentUser = user.Id == currentUserId
            });
        }

        ViewData["Search"] = search;

        return View(model);
    }

    // Displays the form for creating a new user account.
    [HttpGet]
    public IActionResult Create()
    {
        return View(new AdminUserCreateViewModel());
    }

    // Creates a user account and assigns the role selected by the administrator.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminUserCreateViewModel model)
    {
        // Validate the selected role.
        if (!IsValidRole(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Invalid role selected.");
        }

        // Prevent reserved demo email addresses from being used.
        if (IsDemoAccount(model.Email?.Trim()))
        {
            ModelState.AddModelError(nameof(model.Email), "This email address is reserved for a demo account.");
        }

        // Validate the submitted user information.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Ensure account creation and role assignment are completed together.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Verify that the current user still has administrator permissions.
        if (!await IsCurrentAdministratorAsync())
        {
            return Forbid();
        }

        // Initialize the new user account.
        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = false,
            LockoutEnabled = true
        };

        // Create the account and securely hash the password.
        var createResult = await _userManager.CreateAsync(user, model.Password);

        if (!CheckIdentityResult(createResult))
        {
            return View(model);
        }

        // Assign the role selected by the administrator.
        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);

        if (!CheckIdentityResult(roleResult))
        {
            return View(model);
        }

        // Save the account and role assignment.
        await transaction.CommitAsync();

        TempData["AdminSuccess"] = "User account created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Displays the existing information of the selected user account.
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        // Validate the supplied user ID.
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest();
        }

        // Retrieve the selected user account.
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound();
        }

        // Prevent administrators from changing their own account permissions.
        if (user.Id == _userManager.GetUserId(User))
        {
            return Forbid();
        }

        // Retrieve the user's assigned roles.
        var roles = await _userManager.GetRolesAsync(user);

        var model = new AdminUserEditViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Role = roles.Count == 1 ? roles[0] : string.Empty
        };

        ViewData["Email"] = user.Email;

        return View(model);
    }

    // Updates the selected user's full name and assigned role.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminUserEditViewModel model)
    {
        // Validate the submitted user ID.
        if (string.IsNullOrWhiteSpace(model.Id))
        {
            return BadRequest();
        }

        // Validate the selected role.
        if (!IsValidRole(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Invalid role selected.");
        }

        // Start a transaction for user information and role updates.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Verify that the current user still has administrator permissions.
        if (!await IsCurrentAdministratorAsync())
        {
            return Forbid();
        }

        // Retrieve the selected user account.
        var user = await _userManager.FindByIdAsync(model.Id);

        if (user == null)
        {
            return NotFound();
        }

        // Prevent administrators from changing their own account permissions.
        if (user.Id == _userManager.GetUserId(User))
        {
            return Forbid();
        }

        ViewData["Email"] = user.Email;

        // Determine whether the assigned role has changed.
        var currentRoles = await _userManager.GetRolesAsync(user);
        var roleChanged = currentRoles.Count != 1 || !currentRoles.Contains(model.Role);

        // Preserve the expected roles of the fixed development demo accounts.
        if (roleChanged && IsDemoAccount(user.Email))
        {
            ModelState.AddModelError(nameof(model.Role), "The role of a demo account cannot be changed.");
        }

        // Validate the submitted user information.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Update the user's personal information.
        user.FullName = model.FullName.Trim();

        var updateResult = await _userManager.UpdateAsync(user);

        if (!CheckIdentityResult(updateResult))
        {
            return View(model);
        }

        // Update role assignments only when a role change is required.
        if (roleChanged)
        {
            // Remove previous roles before assigning the selected role.
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);

                if (!CheckIdentityResult(removeResult))
                {
                    return View(model);
                }
            }

            // Assign the newly selected role.
            var roleResult = await _userManager.AddToRoleAsync(user, model.Role);

            if (!CheckIdentityResult(roleResult))
            {
                return View(model);
            }

            // Invalidate existing sessions containing outdated role permissions.
            var stampResult = await _userManager.UpdateSecurityStampAsync(user);

            if (!CheckIdentityResult(stampResult))
            {
                return View(model);
            }
        }

        // Save all user information and role changes.
        await transaction.CommitAsync();

        TempData["AdminSuccess"] = "User account updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Activates or deactivates a user account without deleting its database records.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(string id, bool? disabled)
    {
        // Validate the supplied user ID.
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest();
        }

        // Validate the requested account status.
        if (!disabled.HasValue)
        {
            return BadRequest();
        }

        // Start a transaction for account status updates.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // Verify that the current user still has administrator permissions.
        if (!await IsCurrentAdministratorAsync())
        {
            return Forbid();
        }

        // Retrieve the selected user account.
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return NotFound();
        }

        // Prevent administrators from changing their own account status.
        if (user.Id == _userManager.GetUserId(User))
        {
            return Forbid();
        }

        // Avoid unnecessary updates when the account already has the requested status.
        if (IsDisabled(user) == disabled.Value)
        {
            return RedirectToAction(nameof(Index));
        }

        // Enable Identity lockout support for the selected user.
        var result = await _userManager.SetLockoutEnabledAsync(user, true);

        if (result.Succeeded)
        {
            // Use a permanent lockout marker for administrative account deactivation.
            DateTimeOffset? lockoutEnd = disabled.Value ? DateTimeOffset.MaxValue : null;
            result = await _userManager.SetLockoutEndDateAsync(user, lockoutEnd);
        }

        // Reset failed login attempts when reactivating the account.
        if (result.Succeeded && !disabled.Value)
        {
            result = await _userManager.ResetAccessFailedCountAsync(user);
        }

        // Invalidate existing authentication sessions after an account status change.
        if (result.Succeeded)
        {
            result = await _userManager.UpdateSecurityStampAsync(user);
        }

        // Display an error if any account status operation fails.
        if (!result.Succeeded)
        {
            TempData["AdminError"] = "The account status could not be updated.";

            return RedirectToAction(nameof(Index));
        }

        // Save the updated account status.
        await transaction.CommitAsync();

        TempData["AdminSuccess"] = disabled.Value ? "User account deactivated successfully." : "User account activated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Validates that the current administrator is still authorized in the database.
    private async Task<bool> IsCurrentAdministratorAsync()
    {
        var userId = _userManager.GetUserId(User);
        var now = DateTimeOffset.UtcNow;

        // Deny access when the current user ID is unavailable.
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        // Verify the administrator's current role and account status.
        var query = from user in _context.Users
                    join userRole in _context.UserRoles on user.Id equals userRole.UserId
                    join role in _context.Roles on userRole.RoleId equals role.Id
                    where user.Id == userId && role.Name == AppRoles.Administrator
                    && (!user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= now)
                    select user.Id;

        return await query.AnyAsync();
    }

    // Validates that the submitted role is one of the four supported application roles.
    private static bool IsValidRole(string? role)
    {
        return role is AppRoles.Administrator or AppRoles.Organiser or AppRoles.Trainer or AppRoles.Participant;
    }

    // Identifies accounts that are managed by the development IdentitySeeder.
    private static bool IsDemoAccount(string? email)
    {
        return email?.ToLowerInvariant() is "admin@nexscholar.com"
            or "organiser@nexscholar.com"
            or "trainer@nexscholar.com"
            or "participant@nexscholar.com";
    }

    // Determines whether an account has been administratively deactivated.
    private static bool IsDisabled(ApplicationUser user)
    {
        return user.LockoutEnd == DateTimeOffset.MaxValue;
    }

    // Validates an Identity operation and adds its errors to the form validation state.
    private bool CheckIdentityResult(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return true;
        }

        // Add Identity errors to the current form validation state.
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return false;
    }
}