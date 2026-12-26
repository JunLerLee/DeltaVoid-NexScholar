using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;
using NexScholar.Web.Models;

namespace NexScholar.Web.Services;

public static class EventStatusTransitions
{
    public static Task<int> UpdateDueEventsAsync(AppDbContext context, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The transition check time must be UTC.", nameof(nowUtc));
        }

        // Update only Status. SQL Server evaluates eligibility and completion priority in the same statement.
        return DueEvents(context.Events, nowUtc)
            .ExecuteUpdateAsync(setters => setters.SetProperty(e => e.Status, NextStatus(nowUtc)), cancellationToken);
    }

    internal static IQueryable<Event> DueEvents(IQueryable<Event> events, DateTime nowUtc)
    {
        return events.Where(e =>
            (e.Status == EventStatus.Published && e.RegistrationDeadlineUtc <= nowUtc)
            || ((e.Status == EventStatus.Published || e.Status == EventStatus.RegistrationClosed)
                && e.EndAtUtc <= nowUtc));
    }

    internal static Expression<Func<Event, EventStatus>> NextStatus(DateTime nowUtc)
    {
        return e => e.EndAtUtc <= nowUtc ? EventStatus.Completed : EventStatus.RegistrationClosed;
    }
}
