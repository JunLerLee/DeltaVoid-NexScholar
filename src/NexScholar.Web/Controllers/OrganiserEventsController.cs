using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Data;
using NexScholar.Web.Models;
using NexScholar.Web.Models.ViewModels;
using NexScholar.Web.Security;

namespace NexScholar.Web.Controllers;

[Authorize(Roles = AppRoles.Organiser)]
public class OrganiserEventsController : Controller
{
    private const string EditRestrictionMessage =
        "Editing is temporarily limited to Draft events without bookings, pending team confirmation.";
    private const string TrainerAssignmentRestrictionMessage =
        "Trainer assignment is temporarily limited to Draft events without bookings, pending team confirmation.";
    private const string PublishRestrictionMessage = "Only Draft events can be published.";
    private const string CancelBookingRestrictionMessage =
        "Events with bookings cannot be cancelled until booking and refund integration is ready.";

    private static readonly EventStatus[] ActiveStatuses =
        [EventStatus.Draft, EventStatus.Published, EventStatus.RegistrationClosed];

    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrganiserEventsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken,
        [FromQuery] OrganiserEventCategory category = OrganiserEventCategory.Active)
    {
        var ownedEvents = CurrentOrganiserEvents().AsNoTracking();
        var counts = await CountByStatus(ownedEvents)
            .ToDictionaryAsync(item => item.Status, item => item.Count, cancellationToken);

        var events = await WithBookingPresence(FilterByCategory(ownedEvents, category).Include(e => e.Trainer))
            .OrderBy(item => item.Event.StartAtUtc)
            .ThenBy(item => item.Event.EventId)
            .ToListAsync(cancellationToken);

        return View(new OrganiserEventsIndexViewModel
        {
            Category = category,
            ActiveCount = ActiveStatuses.Sum(status => counts.GetValueOrDefault(status)),
            CompletedCount = counts.GetValueOrDefault(EventStatus.Completed),
            CancelledCount = counts.GetValueOrDefault(EventStatus.Cancelled),
            Events = events
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var organiserEvent = await CurrentOrganiserEventsForDisplay()
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (organiserEvent is null)
        {
            return NotFound();
        }

        return View(organiserEvent);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new OrganiserEventCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrganiserEventCreateViewModel model, CancellationToken cancellationToken)
    {
        var organiserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(organiserId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var organiserEvent = new Event
        {
            OrganiserId = organiserId,
            Status = EventStatus.Draft
        };
        ApplyFormValues(organiserEvent, model);

        _context.Events.Add(organiserEvent);
        await _context.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id, CancellationToken cancellationToken)
    {
        var item = await WithBookingPresence(CurrentOrganiserEvents().AsNoTracking())
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        if (!item.CanUpdateDraft)
        {
            return Conflict(EditRestrictionMessage);
        }

        return View(BuildEditForm(item.Event));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, OrganiserEventEditViewModel model,
        CancellationToken cancellationToken)
    {
        // Keep the status and booking check in the same transaction as the update.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var item = await WithBookingPresence(CurrentOrganiserEvents().AsTracking())
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        if (!item.CanUpdateDraft)
        {
            return Conflict(EditRestrictionMessage);
        }

        var organiserEvent = item.Event;
        if (!ModelState.IsValid)
        {
            model.EventId = organiserEvent.EventId;
            model.Currency = organiserEvent.Currency;
            return View(model);
        }

        ApplyFormValues(organiserEvent, model);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["OrganiserEventSuccess"] = "Event updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AssignTrainer([FromRoute] int id, CancellationToken cancellationToken)
    {
        var item = await CurrentOrganiserEventsForDisplay()
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        if (!item.CanUpdateDraft)
        {
            return Conflict(TrainerAssignmentRestrictionMessage);
        }

        return View(await BuildTrainerAssignmentFormAsync(item.Event));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTrainer([FromRoute] int id,
        [FromForm] OrganiserEventAssignTrainerViewModel model, CancellationToken cancellationToken)
    {
        // Recheck the event and the selected account inside the same transaction as the update.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var item = await WithBookingPresence(CurrentOrganiserEvents().AsTracking())
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        if (!item.CanUpdateDraft)
        {
            return Conflict(TrainerAssignmentRestrictionMessage);
        }

        var organiserEvent = item.Event;
        var trainerId = ModelState.IsValid ? await ValidateTrainerIdAsync(model.TrainerId) : null;

        if (!ModelState.IsValid)
        {
            await transaction.RollbackAsync(cancellationToken);

            // Keep the saved selection visible when the submitted trainer is unavailable.
            ModelState.SetModelValue(nameof(model.TrainerId), new ValueProviderResult(organiserEvent.TrainerId ?? string.Empty));
            return View(await BuildTrainerAssignmentFormAsync(organiserEvent));
        }

        organiserEvent.TrainerId = trainerId;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["OrganiserEventSuccess"] = "Trainer assignment updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Publish([FromRoute] int id, CancellationToken cancellationToken)
    {
        var organiserEvent = await CurrentOrganiserEvents().AsNoTracking().Include(e => e.Trainer)
            .SingleOrDefaultAsync(e => e.EventId == id, cancellationToken);

        if (organiserEvent is null)
        {
            return NotFound();
        }

        if (organiserEvent.Status != EventStatus.Draft)
        {
            return Conflict(PublishRestrictionMessage);
        }

        return View(new OrganiserEventPublishViewModel
        {
            Event = organiserEvent,
            BlockingReasons = await GetPublishBlockingReasonsAsync(organiserEvent)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish([FromRoute] int id, [FromForm] OrganiserEventPublishViewModel model,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var organiserEvent = await CurrentOrganiserEvents().AsTracking().Include(e => e.Trainer)
            .SingleOrDefaultAsync(e => e.EventId == id, cancellationToken);

        if (organiserEvent is null)
        {
            return NotFound();
        }

        if (organiserEvent.Status != EventStatus.Draft)
        {
            return Conflict(PublishRestrictionMessage);
        }

        if (!model.ConfirmPublish)
        {
            ModelState.AddModelError(nameof(model.ConfirmPublish), "Confirm that you want to publish this event.");
        }

        model.Event = organiserEvent;
        model.BlockingReasons = await GetPublishBlockingReasonsAsync(organiserEvent);
        if (!ModelState.IsValid || model.BlockingReasons.Count > 0)
        {
            return View(model);
        }

        organiserEvent.Status = EventStatus.Published;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["OrganiserEventSuccess"] = "Event published successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Cancel([FromRoute] int id, CancellationToken cancellationToken)
    {
        var item = await WithBookingPresence(CurrentOrganiserEvents().AsNoTracking())
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        return View(new OrganiserEventCancelViewModel
        {
            Event = item.Event,
            BlockingReason = GetCancellationBlockingReason(item, DateTime.UtcNow)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromRoute] int id, [FromForm] OrganiserEventCancelViewModel model,
        CancellationToken cancellationToken)
    {
        // Keep the status and booking check in the same transaction as cancellation.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var item = await WithBookingPresence(CurrentOrganiserEvents().AsTracking())
            .SingleOrDefaultAsync(item => item.Event.EventId == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        model.Event = item.Event;
        model.BlockingReason = GetCancellationBlockingReason(item, DateTime.UtcNow);
        if (model.BlockingReason is not null)
        {
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View(model);
        }

        if (!model.ConfirmCancel)
        {
            ModelState.AddModelError(nameof(model.ConfirmCancel), "Confirm that you want to cancel this event.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        item.Event.Status = EventStatus.Cancelled;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["OrganiserEventSuccess"] = "Event cancelled. It is now in the Cancelled archive.";
        return RedirectToAction(nameof(Index), new { category = OrganiserEventCategory.Cancelled });
    }

    private static string? GetCancellationBlockingReason(OrganiserEventDisplayViewModel item, DateTime nowUtc)
    {
        return item.Event.Status switch
        {
            EventStatus.Completed => "Completed events cannot be cancelled.",
            EventStatus.Cancelled => "This event has already been cancelled.",
            EventStatus.Published or EventStatus.RegistrationClosed
                when MalaysiaEventTime.AsUtc(item.Event.EndAtUtc) <= nowUtc => "This event has already ended and cannot be cancelled.",
            EventStatus.Draft or EventStatus.Published or EventStatus.RegistrationClosed =>
                item.HasBookings ? CancelBookingRestrictionMessage : null,
            _ => "The event cannot be cancelled in its current status."
        };
    }

    private async Task<IReadOnlyList<string>> GetPublishBlockingReasonsAsync(Event organiserEvent)
    {
        var reasons = new List<string>();
        var trainer = organiserEvent.Trainer;
        if (organiserEvent.TrainerId is null || trainer is null)
        {
            reasons.Add("Assign a trainer before publishing.");
        }
        else if (IsPermanentlyDeactivated(trainer) || !await _userManager.IsInRoleAsync(trainer, AppRoles.Trainer))
        {
            reasons.Add("The assigned trainer is unavailable. Choose a trainer with an active account and the Trainer role.");
        }

        var form = BuildEditForm(organiserEvent);
        var fieldErrors = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), fieldErrors, validateAllProperties: true);
        reasons.AddRange(fieldErrors.Select(error => error.ErrorMessage ?? "Check the event details before publishing."));

        reasons.AddRange(GetPublishScheduleErrors(organiserEvent, DateTime.UtcNow));
        return reasons;
    }

    private static IEnumerable<string> GetPublishScheduleErrors(Event organiserEvent, DateTime nowUtc)
    {
        // Proposed publishing time rules pending team confirmation. Compare the stored instants in UTC.
        var startUtc = MalaysiaEventTime.AsUtc(organiserEvent.StartAtUtc);
        var deadlineUtc = MalaysiaEventTime.AsUtc(organiserEvent.RegistrationDeadlineUtc);

        if (startUtc <= nowUtc)
        {
            yield return "The start time must be in the future.";
        }

        if (deadlineUtc <= nowUtc || deadlineUtc >= startUtc)
        {
            yield return "The registration deadline must be in the future and earlier than the start time.";
        }
    }

    private async Task<string?> ValidateTrainerIdAsync(string? trainerId)
    {
        if (string.IsNullOrEmpty(trainerId))
        {
            return null;
        }

        var trainer = await _userManager.FindByIdAsync(trainerId);
        if (trainer is null || IsPermanentlyDeactivated(trainer) || !await _userManager.IsInRoleAsync(trainer, AppRoles.Trainer))
        {
            ModelState.AddModelError(nameof(OrganiserEventAssignTrainerViewModel.TrainerId),
                "Choose an available trainer or select Unassigned.");
            return null;
        }

        return trainer.Id;
    }

    private async Task<OrganiserEventAssignTrainerViewModel> BuildTrainerAssignmentFormAsync(Event organiserEvent)
    {
        var trainers = await _userManager.GetUsersInRoleAsync(AppRoles.Trainer);
        var now = DateTimeOffset.UtcNow;
        var options = trainers
            .Where(trainer => !IsPermanentlyDeactivated(trainer))
            .OrderBy(trainer => trainer.FullName)
            .ThenBy(trainer => trainer.Email)
            .ThenBy(trainer => trainer.Id)
            .Select(trainer => new SelectListItem(TrainerLabel(trainer, now), trainer.Id))
            .ToList();

        var currentTrainer = organiserEvent.Trainer;
        if (currentTrainer is null && organiserEvent.TrainerId is string currentTrainerId)
        {
            currentTrainer = await _userManager.FindByIdAsync(currentTrainerId);
        }

        var currentTrainerUnavailable = organiserEvent.TrainerId is not null
            && !options.Any(option => option.Value == organiserEvent.TrainerId);

        return new OrganiserEventAssignTrainerViewModel
        {
            EventId = organiserEvent.EventId,
            EventTitle = organiserEvent.Title,
            TrainerId = organiserEvent.TrainerId,
            CurrentTrainer = currentTrainer is null ? "Unassigned" : TrainerLabel(currentTrainer, now),
            UnavailableCurrentTrainerId = currentTrainerUnavailable ? organiserEvent.TrainerId : null,
            TrainerOptions = options
        };
    }

    private static bool IsPermanentlyDeactivated(ApplicationUser user)
    {
        return user.LockoutEnd == DateTimeOffset.MaxValue;
    }

    private static string TrainerLabel(ApplicationUser trainer, DateTimeOffset now)
    {
        var email = string.IsNullOrWhiteSpace(trainer.Email) ? "no email" : trainer.Email;
        var label = $"{trainer.FullName} ({email})";

        if (IsPermanentlyDeactivated(trainer))
        {
            return $"{label} — deactivated";
        }

        if (trainer.LockoutEnabled && trainer.LockoutEnd > now)
        {
            return $"{label} — temporarily locked";
        }

        return label;
    }

    private IQueryable<Event> CurrentOrganiserEvents()
    {
        var organiserId = _userManager.GetUserId(User);

        // StaffEvents grants administrators broad access. This page always requires ownership.
        return QueryScope.StaffEvents(_context, User)
            .Where(e => e.OrganiserId == organiserId);
    }

    private IQueryable<OrganiserEventDisplayViewModel> CurrentOrganiserEventsForDisplay()
    {
        return WithBookingPresence(CurrentOrganiserEvents().AsNoTracking().Include(e => e.Trainer));
    }

    private static IQueryable<OrganiserEventStatusCount> CountByStatus(IQueryable<Event> ownedEvents)
    {
        return ownedEvents.GroupBy(e => e.Status)
            .Select(group => new OrganiserEventStatusCount { Status = group.Key, Count = group.Count() });
    }

    private static IQueryable<Event> FilterByCategory(IQueryable<Event> ownedEvents, OrganiserEventCategory category)
    {
        return category switch
        {
            OrganiserEventCategory.Completed => ownedEvents.Where(e => e.Status == EventStatus.Completed),
            OrganiserEventCategory.Cancelled => ownedEvents.Where(e => e.Status == EventStatus.Cancelled),
            _ => ownedEvents.Where(e => ActiveStatuses.Contains(e.Status))
        };
    }

    private static IQueryable<OrganiserEventDisplayViewModel> WithBookingPresence(IQueryable<Event> events)
    {
        return events.Select(e => new OrganiserEventDisplayViewModel
        {
            Event = e,
            HasBookings = e.Bookings.Any()
        });
    }

    private sealed class OrganiserEventStatusCount
    {
        public EventStatus Status { get; init; }
        public int Count { get; init; }
    }

    private static OrganiserEventEditViewModel BuildEditForm(Event organiserEvent)
    {
        return new OrganiserEventEditViewModel
        {
            EventId = organiserEvent.EventId,
            Currency = organiserEvent.Currency,
            Title = organiserEvent.Title,
            Description = organiserEvent.Description,
            VenueOrLink = organiserEvent.VenueOrLink,
            StartAtMyt = MalaysiaEventTime.ToMalaysia(organiserEvent.StartAtUtc),
            EndAtMyt = MalaysiaEventTime.ToMalaysia(organiserEvent.EndAtUtc),
            RegistrationDeadlineMyt = MalaysiaEventTime.ToMalaysia(organiserEvent.RegistrationDeadlineUtc),
            Fee = organiserEvent.Fee,
            Capacity = organiserEvent.Capacity
        };
    }

    private static void ApplyFormValues(Event organiserEvent, OrganiserEventFormViewModel model)
    {
        organiserEvent.Title = model.Title.Trim();
        organiserEvent.Description = model.Description ?? string.Empty;
        organiserEvent.VenueOrLink = model.VenueOrLink.Trim();

        organiserEvent.StartAtUtc = MalaysiaEventTime.ToStoredUtc(model.StartAtMyt!.Value, organiserEvent.StartAtUtc);
        organiserEvent.EndAtUtc = MalaysiaEventTime.ToStoredUtc(model.EndAtMyt!.Value, organiserEvent.EndAtUtc);
        organiserEvent.RegistrationDeadlineUtc = MalaysiaEventTime.ToStoredUtc(
            model.RegistrationDeadlineMyt!.Value, organiserEvent.RegistrationDeadlineUtc);

        organiserEvent.Fee = model.Fee!.Value;
        organiserEvent.Capacity = model.Capacity!.Value;
    }
}
