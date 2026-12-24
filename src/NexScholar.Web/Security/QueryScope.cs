using System.Security.Claims;
using NexScholar.Web.Data;
using NexScholar.Web.Models;

namespace NexScholar.Web.Security;

// Provides query-level data isolation based on the authenticated user's role and ownership.
public static class QueryScope
{
    // Retrieves the unique identifier of the currently authenticated user.
    private static string? GetCurrentUserId(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    // Restricts staff event records according to event ownership and trainer assignment.
    public static IQueryable<Event> StaffEvents(AppDbContext context, ClaimsPrincipal user)
    {
        var userId = GetCurrentUserId(user);
        var query = context.Events.AsQueryable();

        // Deny access when the user is not authenticated.
        if (string.IsNullOrWhiteSpace(userId))
        {
            return query.Where(e => false);
        }

        // Administrators can access all event records.
        if (user.IsInRole(AppRoles.Administrator))
        {
            return query;
        }

        // Organisers can access only events they created.
        if (user.IsInRole(AppRoles.Organiser))
        {
            return query.Where(e => e.OrganiserId == userId);
        }

        // Trainers can access only events assigned to them.
        if (user.IsInRole(AppRoles.Trainer))
        {
            return query.Where(e => e.TrainerId == userId);
        }

        // Deny access to staff records for all other roles.
        return query.Where(e => false);
    }

    // Restricts booking records according to participant ownership and organiser event ownership.
    public static IQueryable<Booking> Bookings(AppDbContext context, ClaimsPrincipal user)
    {
        var userId = GetCurrentUserId(user);
        var query = context.Bookings.AsQueryable();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return query.Where(b => false);
        }

        // Administrators can access all booking records.
        if (user.IsInRole(AppRoles.Administrator))
        {
            return query;
        }

        // Organisers can access bookings belonging to their own events.
        if (user.IsInRole(AppRoles.Organiser))
        {
            return query.Where(b => b.Event.OrganiserId == userId);
        }

        // Participants can access only their own bookings.
        if (user.IsInRole(AppRoles.Participant))
        {
            return query.Where(b => b.ParticipantId == userId);
        }

        // Deny access to booking records for all other roles.
        return query.Where(b => false);
    }

    // Restricts payment records to bookings that the current user is authorized to access.
    public static IQueryable<Payment> Payments(AppDbContext context, ClaimsPrincipal user)
    {
        var allowedBookings = Bookings(context, user);

        return context.Payments.Where(p => allowedBookings.Any(b => b.BookingId == p.BookingId));
    }

    // Restricts refund records to authorized bookings and their associated payment bookings.
    public static IQueryable<Refund> Refunds(AppDbContext context, ClaimsPrincipal user)
    {
        var allowedBookings = Bookings(context, user);

        return context.Refunds.Where(r => allowedBookings.Any(b => b.BookingId == r.BookingId) && allowedBookings.Any(b => b.BookingId == r.Payment.BookingId));
    }
}
