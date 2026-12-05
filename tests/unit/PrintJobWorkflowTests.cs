using PrintFlow.Api.Models;
using PrintFlow.Api.Services;

namespace PrintFlow.Api.Tests;

public sealed class PrintJobWorkflowTests
{
    [Fact]
    public void UnpaidJobCannotEnterThePrintQueue()
    {
        var job = new PrintingJob
        {
            Status = PrintJobStatus.AwaitingPayment,
            Payment = new PaymentRecord { Status = PaymentStatus.Pending }
        };

        var approved = PrintJobWorkflow.ApproveForQueue(job, DateTime.UtcNow);

        Assert.False(approved);
        Assert.Equal(PrintJobStatus.AwaitingPayment, job.Status);
    }

    [Fact]
    public void JobMustBePaidAndApprovedBeforeQueueEntry()
    {
        var job = new PrintingJob
        {
            Status = PrintJobStatus.AwaitingPayment,
            Payment = new PaymentRecord { Status = PaymentStatus.Pending }
        };

        Assert.True(PrintJobWorkflow.ConfirmPayment(job, "PAY-123", DateTime.UtcNow));
        Assert.Equal(PrintJobStatus.AwaitingApproval, job.Status);
        Assert.True(PrintJobWorkflow.ApproveForQueue(job, DateTime.UtcNow));
        Assert.Equal(PrintJobStatus.Queued, job.Status);
    }

    [Fact]
    public void RejectsConfirmationWhenJobIsNotWaitingForPayment()
    {
        var job = new PrintingJob
        {
            Status = PrintJobStatus.Queued,
            Payment = new PaymentRecord { Status = PaymentStatus.Confirmed }
        };

        Assert.False(PrintJobWorkflow.ConfirmPayment(job, "PAY-123", DateTime.UtcNow));
    }
}
