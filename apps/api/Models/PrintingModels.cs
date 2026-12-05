using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;

namespace PrintFlow.Api.Models;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PricingConfiguration
{
    public int Id { get; set; } = 1;
    public int Version { get; set; } = 1;
    public string Currency { get; set; } = "TZS";
    public decimal BlackAndWhitePageRate { get; set; } = 300m;
    public decimal ColourPageRate { get; set; } = 1000m;
    public decimal PaperSheetRate { get; set; } = 100m;
    public decimal A3PaperSurcharge { get; set; } = 200m;
    public decimal A5PaperDiscount { get; set; } = 25m;
    public decimal MinimumOrderCharge { get; set; } = 500m;
    public decimal TaxRate { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UploadedDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OriginalFileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public string StorageKey { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long SizeBytes { get; set; }
    public int? DetectedPageCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PrintingJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JobReference { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
    public string RequestFingerprint { get; set; } = "";
    public Guid DocumentId { get; set; }
    public UploadedDocument Document { get; set; } = null!;
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public int PageCount { get; set; }
    public int Copies { get; set; }
    public bool IsColour { get; set; }
    public PaperSizeOption PaperSize { get; set; }
    public bool Duplex { get; set; }
    public PageOrientation Orientation { get; set; }
    public PrintJobStatus Status { get; set; } = PrintJobStatus.AwaitingPayment;
    public decimal QuotedTotal { get; set; }
    public string Currency { get; set; } = "TZS";
    public int PricingVersion { get; set; }
    public string PriceBreakdownJson { get; set; } = "{}";
    public int PrintAttempts { get; set; }
    public string? LeaseToken { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public string? LastPrintError { get; set; }
    public string? CompletionProvider { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public PaymentRecord? Payment { get; set; }
}

public sealed class PaymentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PrintingJobId { get; set; }
    public PrintingJob PrintingJob { get; set; } = null!;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TZS";
    public string? Reference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAtUtc { get; set; }
}

public enum PaperSizeOption
{
    A4,
    A3,
    A5
}

public enum PageOrientation
{
    Portrait,
    Landscape
}

public enum PrintJobStatus
{
    AwaitingPayment,
    AwaitingApproval,
    Queued,
    Processing,
    Printing,
    Completed,
    Failed,
    Cancelled,
    Refunded
}

public enum PaymentStatus
{
    Pending,
    Confirmed,
    Failed,
    Refunded
}

public sealed record CreatePrintQuoteRequest(
    [property: Required] string CustomerName,
    [property: Required, EmailAddress] string CustomerEmail,
    Guid DocumentId,
    [property: Range(1, 500)] int PageCount,
    [property: Range(1, 100)] int Copies,
    bool IsColour,
    PaperSizeOption PaperSize,
    bool Duplex,
    PageOrientation Orientation);

public sealed record PriceBreakdown(
    decimal PrintedPagesCharge,
    decimal PaperCharge,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    string Currency,
    int PricingVersion);

public sealed record PrintQuoteResponse(PriceBreakdown Breakdown, int PhysicalSheets);

public static class PriceBreakdownSerialization
{
    public static string Serialize(PriceBreakdown breakdown) => JsonSerializer.Serialize(breakdown);
}

public sealed record LoginRequest(string Email, string Password);
public sealed record PaymentConfirmationRequest(string Reference);
public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc);
public sealed record PrintResultRequest(bool Succeeded, string ProviderName, string? Error);
public sealed record UpdatePricingRequest(
    string Currency,
    decimal BlackAndWhitePageRate,
    decimal ColourPageRate,
    decimal PaperSheetRate,
    decimal A3PaperSurcharge,
    decimal A5PaperDiscount,
    decimal MinimumOrderCharge,
    decimal TaxRate);
