using Microsoft.AspNetCore.Identity;

namespace NexScholar.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}

public enum EventStatus { Draft, Published, RegistrationClosed, Cancelled, Completed }
public enum BookingStatus { Held, Confirmed, Queued, Expired, Cancelled, Refunded }
public enum PaymentStatus { Succeeded, Declined, Failed }
public enum RefundStatus { Pending, Completed, Failed }
public enum WebhookOutcome { Accepted, DuplicateIgnored, RejectedInvalidSignature, RejectedDataMismatch }

public class Event
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OrganiserId { get; set; } = string.Empty;
    public ApplicationUser? Organiser { get; set; }
    public string? TrainerId { get; set; }
    public ApplicationUser? Trainer { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public DateTime RegistrationDeadlineUtc { get; set; }
    public string VenueOrLink { get; set; } = string.Empty;
    public decimal Fee { get; set; }
    public string Currency { get; set; } = "MYR";
    public int Capacity { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<LearningMaterial> LearningMaterials { get; set; } = new List<LearningMaterial>();
}

public class Booking
{
    public int BookingId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string ParticipantId { get; set; } = string.Empty;
    public ApplicationUser Participant { get; set; } = null!;
    public BookingStatus Status { get; set; } = BookingStatus.Held;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? HoldExpiresAtUtc { get; set; }
    public DateTime? QueuedAtUtc { get; set; }
    public string QrToken { get; set; } = Guid.NewGuid().ToString("N");

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
    public Attendance? Attendance { get; set; }
    public Feedback? Feedback { get; set; }
    public Certificate? Certificate { get; set; }
}

public class Payment
{
    public int PaymentId { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "MYR";
    public PaymentStatus Status { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
}

public class Refund
{
    public int RefundId { get; set; }
    public int PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string? GatewayRefundId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public RefundStatus Status { get; set; } = RefundStatus.Pending;
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}

public class WebhookAuditLog
{
    public int WebhookAuditLogId { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string RawPayload { get; set; } = string.Empty;
    public string ReceivedSignature { get; set; } = string.Empty;
    public WebhookOutcome Outcome { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
}

public class LearningMaterial
{
    public int LearningMaterialId { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Attendance
{
    public int AttendanceId { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string CheckedInByOrganiserId { get; set; } = string.Empty;
    public DateTime CheckedInAtUtc { get; set; } = DateTime.UtcNow;
}

public class Feedback
{
    public int FeedbackId { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int Rating { get; set; }
    public string Comments { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Certificate
{
    public int CertificateId { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string VerificationCode { get; set; } = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}