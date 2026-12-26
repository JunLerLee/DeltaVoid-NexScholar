using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Security;

namespace NexScholar.Web.Controllers;

[Authorize(Roles = AppRoles.Organiser)]
public class OrganiserDashboardController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}