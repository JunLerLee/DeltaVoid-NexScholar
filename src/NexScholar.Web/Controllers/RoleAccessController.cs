using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexScholar.Web.Security;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;

namespace NexScholar.Web.Controllers;

[Authorize]
public class RoleAccessController : Controller
{
    private readonly IWebHostEnvironment _environment;
    private readonly AppDbContext _context;

    // Initializes the controller with the hosting environment and database context.
    public RoleAccessController(IWebHostEnvironment environment, AppDbContext context)
    {
        _environment = environment;
        _context = context;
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

    // Displays authorized record identifiers to verify query-level data isolation during development.
    [HttpGet]
    public async Task<IActionResult> DataScope()
    {
        // Prevent access to the testing endpoint outside the development environment.
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        // Retrieve only the records permitted by the current user's role and ownership.
        var eventIds = await QueryScope.StaffEvents(_context, User).Select(e => e.EventId).ToListAsync();
        var bookingIds = await QueryScope.Bookings(_context, User).Select(b => b.BookingId).ToListAsync();
        var paymentIds = await QueryScope.Payments(_context, User).Select(p => p.PaymentId).ToListAsync();
        var refundIds = await QueryScope.Refunds(_context, User).Select(r => r.RefundId).ToListAsync();

        // Return authorized record identifiers for testing without exposing sensitive record contents.
        return Json(new
        {
            UserName = User.Identity?.Name,
            EventIds = eventIds,
            BookingIds = bookingIds,
            PaymentIds = paymentIds,
            RefundIds = refundIds
        });
    }

    // Verifies that users can retrieve only booking records they are authorized to access.
    [HttpGet]
    [Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Organiser + "," + AppRoles.Participant)]
    public async Task<IActionResult> BookingDetails(int id)
    {
        // Restrict this testing endpoint to the development environment.
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        // Search for the requested booking within the authorized query scope.
        var booking = await QueryScope.Bookings(_context, User)
            .Where(b => b.BookingId == id)
            .Select(b => new { b.BookingId, b.EventId })
            .SingleOrDefaultAsync();

        // Return 404 when the booking does not exist or is not accessible.
        if (booking == null)
        {
            return NotFound();
        }

        return Json(booking);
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
