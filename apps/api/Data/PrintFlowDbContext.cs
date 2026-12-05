using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Api.Models;

namespace PrintFlow.Api.Data;

public sealed class PrintFlowDbContext(DbContextOptions<PrintFlowDbContext> options)
	: IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
	public DbSet<PricingConfiguration> PricingConfigurations => Set<PricingConfiguration>();
	public DbSet<UploadedDocument> UploadedDocuments => Set<UploadedDocument>();
	public DbSet<PrintingJob> PrintingJobs => Set<PrintingJob>();
	public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();

	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);

		builder.Entity<PricingConfiguration>(entity =>
		{
			entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
			entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
			entity.Property(x => x.BlackAndWhitePageRate).HasPrecision(18, 2);
			entity.Property(x => x.ColourPageRate).HasPrecision(18, 2);
			entity.Property(x => x.A3PaperSurcharge).HasPrecision(18, 2);
			entity.Property(x => x.A5PaperDiscount).HasPrecision(18, 2);
			entity.Property(x => x.PaperSheetRate).HasPrecision(18, 2);
			entity.Property(x => x.MinimumOrderCharge).HasPrecision(18, 2);
			entity.Property(x => x.TaxRate).HasPrecision(6, 4);
		});

		builder.Entity<UploadedDocument>(entity =>
		{
			entity.HasKey(x => x.Id);
			entity.HasIndex(x => x.StorageKey).IsUnique();
			entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
			entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
			entity.Property(x => x.StorageKey).HasMaxLength(80).IsRequired();
			entity.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
		});

		builder.Entity<PrintingJob>(entity =>
		{
			entity.HasKey(x => x.Id);
			entity.HasIndex(x => x.JobReference).IsUnique();
			entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
			entity.HasIndex(x => x.IdempotencyKey).IsUnique();
			entity.Property(x => x.JobReference).HasMaxLength(20).IsRequired();
			entity.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
			entity.Property(x => x.RequestFingerprint).HasMaxLength(64).IsRequired();
			entity.Property(x => x.LeaseToken).HasMaxLength(64);
			entity.Property(x => x.LastPrintError).HasMaxLength(1000);
			entity.Property(x => x.CompletionProvider).HasMaxLength(80);
			entity.Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
			entity.Property(x => x.CustomerEmail).HasMaxLength(254).IsRequired();
			entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
			entity.Property(x => x.QuotedTotal).HasPrecision(18, 2);
			entity.Property(x => x.PriceBreakdownJson).HasColumnType("nvarchar(max)").IsRequired();
			entity.HasOne(x => x.Document)
				.WithMany()
				.HasForeignKey(x => x.DocumentId)
				.OnDelete(DeleteBehavior.Restrict);
		});

		builder.Entity<PaymentRecord>(entity =>
		{
			entity.HasKey(x => x.Id);
			entity.HasIndex(x => x.PrintingJobId).IsUnique();
			entity.Property(x => x.Amount).HasPrecision(18, 2);
			entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
			entity.Property(x => x.Reference).HasMaxLength(100);
			entity.HasOne(x => x.PrintingJob)
				.WithOne(x => x.Payment)
				.HasForeignKey<PaymentRecord>(x => x.PrintingJobId)
				.OnDelete(DeleteBehavior.Restrict);
		});
	}
}
