using PrintFlow.Api.Models;

namespace PrintFlow.Api.Services;

public static class PrintJobWorkflow
{
    public static bool ConfirmPayment(PrintingJob job, string reference, DateTime confirmedAtUtc)
    {
        if (job.Status != PrintJobStatus.AwaitingPayment
            || job.Payment?.Status != PaymentStatus.Pending
            || string.IsNullOrWhiteSpace(reference)
            || reference.Trim().Length > 100)
        {
            return false;
        }

        job.Payment.Status = PaymentStatus.Confirmed;
        job.Payment.Reference = reference.Trim();
        job.Payment.ConfirmedAtUtc = DateTime.SpecifyKind(confirmedAtUtc, DateTimeKind.Utc);
        job.Status = PrintJobStatus.AwaitingApproval;
        job.UpdatedAtUtc = DateTime.SpecifyKind(confirmedAtUtc, DateTimeKind.Utc);
        return true;
    }

    public static bool ApproveForQueue(PrintingJob job, DateTime approvedAtUtc)
    {
        if (job.Payment?.Status != PaymentStatus.Confirmed
            || job.Status != PrintJobStatus.AwaitingApproval)
        {
            return false;
        }

        job.Status = PrintJobStatus.Queued;
        job.UpdatedAtUtc = DateTime.SpecifyKind(approvedAtUtc, DateTimeKind.Utc);
        return true;
    }
}
