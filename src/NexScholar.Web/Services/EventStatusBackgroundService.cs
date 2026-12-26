using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;

namespace NexScholar.Web.Services;

public sealed class EventStatusBackgroundService : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EventStatusBackgroundService> _logger;
    private readonly TimeProvider _timeProvider;

    public EventStatusBackgroundService(IServiceScopeFactory scopeFactory, ILogger<EventStatusBackgroundService> logger,
        TimeProvider? timeProvider = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval, _timeProvider);

        try
        {
            do
            {
                stoppingToken.ThrowIfCancellationRequested();
                await UpdateStatusesAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is shutting down.
        }
    }

    private async Task UpdateStatusesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var updated = await EventStatusTransitions.UpdateDueEventsAsync(
                context, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

            if (updated > 0)
            {
                _logger.LogInformation("Automatically updated the status of {EventCount} events.", updated);
            }
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException || exception.InnerException is DbException)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(exception, "The event status check failed. The service will retry on the next tick.");
            }
        }
    }
}
