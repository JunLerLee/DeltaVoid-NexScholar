using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using NexScholar.Web.ModelBinding;

namespace NexScholar.Web.Models.ViewModels;

public abstract class OrganiserEventFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "Venue or link is required.")]
    [StringLength(300)]
    [Display(Name = "Venue or link")]
    public string VenueOrLink { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start time is required.")]
    [Display(Name = "Start time (MYT, UTC+8)")]
    [ModelBinder(BinderType = typeof(MalaysiaDateTimeLocalBinder))]
    public DateTime? StartAtMyt { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    [Display(Name = "End time (MYT, UTC+8)")]
    [ModelBinder(BinderType = typeof(MalaysiaDateTimeLocalBinder))]
    public DateTime? EndAtMyt { get; set; }

    [Required(ErrorMessage = "Registration deadline is required.")]
    [Display(Name = "Registration deadline (MYT, UTC+8)")]
    [ModelBinder(BinderType = typeof(MalaysiaDateTimeLocalBinder))]
    public DateTime? RegistrationDeadlineMyt { get; set; }

    [Required(ErrorMessage = "Fee is required.")]
    [Range(typeof(decimal), "0", "99999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Fee must be between 0 and 99,999,999.99.")]
    public decimal? Fee { get; set; }

    [Required(ErrorMessage = "Capacity is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be greater than zero.")]
    public int? Capacity { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var startUtc = MalaysiaEventTime.ToUtc(StartAtMyt);
        var endUtc = MalaysiaEventTime.ToUtc(EndAtMyt);

        if (StartAtMyt.HasValue && startUtc is null)
        {
            yield return new ValidationResult("Enter a valid start time in MYT.", new[] { nameof(StartAtMyt) });
        }

        if (EndAtMyt.HasValue && endUtc is null)
        {
            yield return new ValidationResult("Enter a valid end time in MYT.", new[] { nameof(EndAtMyt) });
        }

        if (RegistrationDeadlineMyt.HasValue && MalaysiaEventTime.ToUtc(RegistrationDeadlineMyt) is null)
        {
            yield return new ValidationResult("Enter a valid registration deadline in MYT.", new[] { nameof(RegistrationDeadlineMyt) });
        }

        if (startUtc is DateTime start && endUtc is DateTime end && end <= start)
        {
            yield return new ValidationResult("End time must be later than start time.", new[] { nameof(EndAtMyt) });
        }

        if (Fee is decimal fee && decimal.Round(fee, 2) != fee)
        {
            yield return new ValidationResult("Fee must be representable with two decimal places.", new[] { nameof(Fee) });
        }
    }
}

public sealed class OrganiserEventCreateViewModel : OrganiserEventFormViewModel
{
}

public sealed class OrganiserEventEditViewModel : OrganiserEventFormViewModel
{
    [BindNever]
    public int EventId { get; set; }

    [BindNever]
    public string Currency { get; set; } = string.Empty;
}

public sealed class OrganiserEventAssignTrainerViewModel
{
    [BindRequired]
    [Display(Name = "Trainer")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? TrainerId { get; set; }

    [BindNever]
    public int EventId { get; init; }

    [BindNever]
    public string EventTitle { get; init; } = string.Empty;

    [BindNever]
    public string CurrentTrainer { get; init; } = string.Empty;

    [BindNever]
    public string? UnavailableCurrentTrainerId { get; init; }

    [BindNever]
    public IReadOnlyList<SelectListItem> TrainerOptions { get; init; } = [];
}

public sealed class OrganiserEventDisplayViewModel
{
    public required Event Event { get; init; }
    public bool HasBookings { get; init; }
    public bool CanUpdateDraft => Event.Status == EventStatus.Draft && !HasBookings;
}

public enum OrganiserEventCategory
{
    Active,
    Completed,
    Cancelled
}

public sealed class OrganiserEventsIndexViewModel
{
    public OrganiserEventCategory Category { get; init; }
    public int ActiveCount { get; init; }
    public int CompletedCount { get; init; }
    public int CancelledCount { get; init; }
    public required IReadOnlyList<OrganiserEventDisplayViewModel> Events { get; init; }
}

public sealed class OrganiserEventPublishViewModel
{
    public bool ConfirmPublish { get; set; }

    [BindNever]
    [ValidateNever]
    public Event Event { get; set; } = null!;

    [BindNever]
    public IReadOnlyList<string> BlockingReasons { get; set; } = [];
}

public sealed class OrganiserEventCancelViewModel
{
    public bool ConfirmCancel { get; set; }

    [BindNever]
    [ValidateNever]
    public Event Event { get; set; } = null!;

    [BindNever]
    public string? BlockingReason { get; set; }
}
