namespace NexScholar.PaymentGateway.Models;

public class CheckoutSession
{
    public int CheckoutSessionId { get; set; }
    public string SessionToken { get; set; } = Guid.NewGuid().ToString("N");
    public string BookingReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "MYR";
    public string CallbackUrl { get; set; } = string.Empty;
    public string ReturnUrl { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class GatewayTransaction
{
    public int GatewayTransactionId { get; set; }
    public string TransactionRef { get; set; } = $"TXN-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    public int CheckoutSessionId { get; set; }
    public CheckoutSession CheckoutSession { get; set; } = null!;
    public string CardLast4 { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty; // Succeeded, Declined, Failed
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}

public class GatewayRefund
{
    public int GatewayRefundId { get; set; }
    public string RefundRef { get; set; } = $"REF-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    public int GatewayTransactionId { get; set; }
    public GatewayTransaction GatewayTransaction { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Completed";
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}