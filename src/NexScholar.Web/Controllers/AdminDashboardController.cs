using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Security;
using NexScholar.Web.Services;

namespace NexScholar.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public class AdminDashboardController : Controller
{
    private readonly IDemoSeeder _demoSeeder;
    private readonly IWebHostEnvironment _environment;

    public AdminDashboardController(
        IDemoSeeder demoSeeder,
        IWebHostEnvironment environment)
    {
        _demoSeeder = demoSeeder;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.DemoSeederEnabled =
            _environment.IsDevelopment();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeedDemoData(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        TempData["DemoSeederMessage"] =
            await _demoSeeder.SeedAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }
}