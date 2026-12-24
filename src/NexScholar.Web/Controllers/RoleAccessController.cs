using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Security;

namespace NexScholar.Web.Controllers;

[Authorize]
public class RoleAccessController : Controller
{
    private readonly IWebHostEnvironment _environment;

    // Initializes the controller with the current hosting environment.
    public RoleAccessController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    // Verifies that only users with the Administrator role can access this endpoint.
    [HttpGet]
    [Authorize(Roles = AppRoles.Administrator)]
    public IActionResult Administrator()
    {
        return GrantAccess(AppRoles.Administrator);
    }

    // Verifies that only users with the Organiser role can access this endpoint.
    [HttpGet]
    [Authorize(Roles = AppRoles.Organiser)]
    public IActionResult Organiser()
    {
        return GrantAccess(AppRoles.Organiser);
    }

    // Verifies that only users with the Trainer role can access this endpoint.
    [HttpGet]
    [Authorize(Roles = AppRoles.Trainer)]
    public IActionResult Trainer()
    {
        return GrantAccess(AppRoles.Trainer);
    }

    // Verifies that only users with the Participant role can access this endpoint.
    [HttpGet]
    [Authorize(Roles = AppRoles.Participant)]
    public IActionResult Participant()
    {
        return GrantAccess(AppRoles.Participant);
    }

    // Returns a role verification message during development only.
    private IActionResult GrantAccess(string role)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        return Content($"Access granted. Role: {role}");
    }
}
