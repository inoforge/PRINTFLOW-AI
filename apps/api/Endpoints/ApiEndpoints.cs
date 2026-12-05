using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Api.Data;
using PrintFlow.Api.Models;
using PrintFlow.Api.Services;

namespace PrintFlow.Api.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapPrintFlowApi(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api");

        api.MapPost("/auth/login", async (
            LoginRequest login,
            UserManager<ApplicationUser> users,
            SignInManager<ApplicationUser> signInManager,
            AccessTokenService tokens,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrEmpty(login.Password))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["credentials"] = ["Enter both an email address and password."]
                });
            }

            var user = await users.FindByEmailAsync(login.Email.Trim());
            if (user is null
                || !(await signInManager.CheckPasswordSignInAsync(user, login.Password, lockoutOnFailure: true)).Succeeded)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Invalid email or password.");
            }

            var (token, expiresAtUtc) = await tokens.CreateAsync(user, cancellationToken);
            return Results.Ok(new LoginResponse(token, expiresAtUtc));
        }).RequireRateLimiting("auth").WithName("AdminLogin");

        api.MapPost("/documents", async (
            HttpRequest request,
            DocumentUploadService documents,
            CancellationToken cancellationToken) =>
        {
            if (!request.HasFormContentType)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status415UnsupportedMediaType,
                    title: "Upload must use multipart/form-data.");
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");
            if (file is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["file"] = ["Select a file to upload."]
                });
            }

            try
            {
                var document = await documents.SaveAsync(file, cancellationToken);
                return Results.Created($"/api/documents/{document.Id}", new
                {
                    document.Id,
                    document.OriginalFileName,
                    document.ContentType,
                    document.SizeBytes,
                    document.DetectedPageCount,
                    processingStatus = "ReadyForReview",
                    pageCountNotice = "Page count is not inferred for this format; confirm it before requesting a quote."
                });
            }
            catch (InvalidDataException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["file"] = [exception.Message]
                });
            }
        }).RequireRateLimiting("upload").WithName("UploadDocument");

        api.MapPost("/quotes", async (
            CreatePrintQuoteRequest quote,
            PrintFlowDbContext database,
            PricingService pricing,
            CancellationToken cancellationToken) =>
        {
            var errors = ValidateQuote(quote, requireDocument: true);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var documentExists = await database.UploadedDocuments
                .AnyAsync(x => x.Id == quote.DocumentId, cancellationToken);
            if (!documentExists)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["documentId"] = ["Upload a document before requesting a quote."]
                });
            }

            return Results.Ok(await pricing.CalculateAsync(
                    quote.PageCount,
                    quote.Copies,
                    quote.IsColour,
                    quote.PaperSize,
                    quote.Duplex,
                    cancellationToken));
        }).WithName("CreateQuote");

        api.MapPost("/jobs", async (
            CreatePrintQuoteRequest requestBody,
            HttpRequest request,
            PrintFlowDbContext database,
            PricingService pricing,
            CancellationToken cancellationToken) =>
        {
            var errors = ValidateQuote(requestBody, requireDocument: true);
            var idempotencyKey = request.Headers["Idempotency-Key"].ToString();
            if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length is < 8 or > 100)
            {
                errors["Idempotency-Key"] = ["Provide an idempotency key between 8 and 100 characters."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var fingerprint = Fingerprint(requestBody);
            var previous = await database.PrintingJobs
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, cancellationToken);
            if (previous is not null)
            {
                return previous.RequestFingerprint == fingerprint
                    ? Results.Ok(ToJobReceipt(previous))
                    : Results.Conflict(new { title = "The idempotency key was already used for a different request." });
            }

            var documentExists = await database.UploadedDocuments
                .AnyAsync(x => x.Id == requestBody.DocumentId, cancellationToken);
            if (!documentExists)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["documentId"] = ["The uploaded document was not found or has expired."]
                });
            }

            var price = await pricing.CalculateAsync(
                requestBody.PageCount,
                requestBody.Copies,
                requestBody.IsColour,
                requestBody.PaperSize,
                requestBody.Duplex,
                cancellationToken);
            var job = new PrintingJob
            {
                JobReference = $"PF{Convert.ToHexString(RandomNumberGenerator.GetBytes(8))}",
                IdempotencyKey = idempotencyKey,
                RequestFingerprint = fingerprint,
                DocumentId = requestBody.DocumentId,
                CustomerName = requestBody.CustomerName.Trim(),
                CustomerEmail = requestBody.CustomerEmail.Trim(),
                PageCount = requestBody.PageCount,
                Copies = requestBody.Copies,
                IsColour = requestBody.IsColour,
                PaperSize = requestBody.PaperSize,
                Duplex = requestBody.Duplex,
                Orientation = requestBody.Orientation,
                Status = PrintJobStatus.AwaitingPayment,
                QuotedTotal = price.Total,
                Currency = price.Currency,
                PricingVersion = price.PricingVersion,
                PriceBreakdownJson = JsonSerializer.Serialize(price)
            };
            job.Payment = new PaymentRecord
            {
                PrintingJobId = job.Id,
                Status = PaymentStatus.Pending,
                Amount = price.Total,
                Currency = price.Currency
            };
            database.PrintingJobs.Add(job);
            try
            {
                await database.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                var raced = await database.PrintingJobs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, cancellationToken);
                if (raced is null)
                {
                    throw;
                }

                return raced.RequestFingerprint == fingerprint
                    ? Results.Ok(ToJobReceipt(raced))
                    : Results.Conflict(new { title = "The idempotency key was already used for a different request." });
            }

            return Results.Created($"/api/jobs/{job.JobReference}", ToJobReceipt(job));
        }).WithName("CreatePrintJob");

        api.MapGet("/jobs/{reference}", async (
            string reference,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            var job = await database.PrintingJobs
                .AsNoTracking()
                .Where(x => x.JobReference == reference)
                .Select(x => new
                {
                    x.JobReference,
                    status = x.Status.ToString(),
                    paymentStatus = x.Payment!.Status.ToString(),
                    x.QuotedTotal,
                    x.Currency,
                    x.CreatedAtUtc,
                    x.UpdatedAtUtc,
                    x.CompletionProvider
                })
                .SingleOrDefaultAsync(cancellationToken);

            return job is null ? Results.NotFound() : Results.Ok(job);
        }).WithName("TrackPrintJob");

        var admin = api.MapGroup("/admin").RequireAuthorization(policy => policy.RequireRole("Admin"));
        admin.MapGet("/pricing", async (
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            var rules = await database.PricingConfigurations
                .AsNoTracking()
                .SingleAsync(x => x.Id == 1, cancellationToken);
            return Results.Ok(rules);
        }).WithName("GetPricingConfiguration");

        admin.MapPut("/pricing", async (
            UpdatePricingRequest requestBody,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            var errors = ValidatePricing(requestBody);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var rules = await database.PricingConfigurations
                .SingleAsync(x => x.Id == 1, cancellationToken);
            rules.Currency = requestBody.Currency.Trim().ToUpperInvariant();
            rules.BlackAndWhitePageRate = requestBody.BlackAndWhitePageRate;
            rules.ColourPageRate = requestBody.ColourPageRate;
            rules.PaperSheetRate = requestBody.PaperSheetRate;
            rules.A3PaperSurcharge = requestBody.A3PaperSurcharge;
            rules.A5PaperDiscount = requestBody.A5PaperDiscount;
            rules.MinimumOrderCharge = requestBody.MinimumOrderCharge;
            rules.TaxRate = requestBody.TaxRate;
            rules.Version = checked(rules.Version + 1);
            rules.UpdatedAtUtc = DateTime.UtcNow;
            await database.SaveChangesAsync(cancellationToken);
            return Results.Ok(rules);
        }).WithName("UpdatePricingConfiguration");

        admin.MapGet("/jobs", async (
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
            await database.PrintingJobs
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(100)
                .Select(x => new
                {
                    x.Id,
                    x.JobReference,
                    x.CustomerName,
                    x.CustomerEmail,
                    status = x.Status.ToString(),
                    paymentStatus = x.Payment!.Status.ToString(),
                    x.QuotedTotal,
                    x.Currency,
                    x.CreatedAtUtc,
                    x.CompletionProvider
                })
                .ToListAsync(cancellationToken))
            .WithName("ListAdminJobs");

        admin.MapPost("/jobs/{id:guid}/confirm-payment", async (
            Guid id,
            PaymentConfirmationRequest confirmation,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            var job = await database.PrintingJobs
                .Include(x => x.Payment)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (job?.Payment is null)
            {
                return Results.NotFound();
            }

            if (job.Payment.Status == PaymentStatus.Confirmed)
            {
                return Results.Ok(ToJobReceipt(job));
            }

            if (!PrintJobWorkflow.ConfirmPayment(job, confirmation.Reference, DateTime.UtcNow))
            {
                return Results.Conflict(new { title = "Payment cannot be confirmed in the current job state." });
            }

            await database.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToJobReceipt(job));
        }).WithName("ConfirmManualPayment");

        admin.MapPost("/jobs/{id:guid}/approve", async (
            Guid id,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            var job = await database.PrintingJobs
                .Include(x => x.Payment)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (job is null)
            {
                return Results.NotFound();
            }

            if (!PrintJobWorkflow.ApproveForQueue(job, DateTime.UtcNow))
            {
                return Results.Conflict(new
                {
                    title = "Only paid jobs awaiting approval can enter the print queue."
                });
            }

            await database.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToJobReceipt(job));
        }).WithName("ApprovePaidJob");

        api.MapPost("/print-agent/jobs/claim", async (
            HttpRequest request,
            IConfiguration configuration,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            if (!HasAgentKey(request, configuration))
            {
                return Results.Unauthorized();
            }

            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);
            var now = DateTime.UtcNow;
            await database.PrintingJobs
                .Where(x => x.Status == PrintJobStatus.Processing
                    && x.PrintAttempts >= 3
                    && x.LeaseExpiresAtUtc < now)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Status, PrintJobStatus.Failed)
                    .SetProperty(x => x.LeaseToken, (string?)null)
                    .SetProperty(x => x.LeaseExpiresAtUtc, (DateTime?)null)
                    .SetProperty(x => x.LastPrintError, "Print agent lease expired after the maximum attempts.")
                    .SetProperty(x => x.UpdatedAtUtc, now), cancellationToken);
            var job = await database.PrintingJobs
                .FromSqlRaw(
                    """
                    SELECT TOP (1) j.*
                    FROM [PrintingJobs] AS j WITH (UPDLOCK, READPAST, ROWLOCK)
                    INNER JOIN [PaymentRecords] AS p WITH (UPDLOCK, READPAST, ROWLOCK)
                        ON p.[PrintingJobId] = j.[Id]
                    WHERE p.[Status] = {0}
                      AND (j.[Status] = {1}
                           OR (j.[Status] = {2} AND j.[LeaseExpiresAtUtc] < {3}))
                      AND j.[PrintAttempts] < 3
                    ORDER BY j.[CreatedAtUtc]
                    """,
                    (int)PaymentStatus.Confirmed,
                    (int)PrintJobStatus.Queued,
                    (int)PrintJobStatus.Processing,
                    now)
                .AsTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (job is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return Results.NoContent();
            }

            job.Status = PrintJobStatus.Processing;
            job.PrintAttempts++;
            job.LeaseToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            job.LeaseExpiresAtUtc = now.AddMinutes(2);
            job.UpdatedAtUtc = now;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Ok(new
            {
                job.Id,
                job.JobReference,
                job.LeaseToken,
                job.DocumentId,
                job.PageCount,
                job.Copies,
                job.IsColour,
                paperSize = job.PaperSize.ToString(),
                job.Duplex,
                orientation = job.Orientation.ToString(),
                attempt = job.PrintAttempts
            });
        }).WithName("ClaimAuthorizedPrintJob");

        api.MapGet("/print-agent/jobs/{id:guid}/document", async (
            Guid id,
            HttpRequest request,
            IConfiguration configuration,
            PrintFlowDbContext database,
            IWebHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            if (!HasAgentKey(request, configuration))
            {
                return Results.Unauthorized();
            }

            var document = await database.UploadedDocuments
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (document is null)
            {
                return Results.NotFound();
            }

            var rootSetting = configuration["FileStorage:RootPath"] ?? "App_Data/uploads";
            var root = Path.GetFullPath(Path.IsPathRooted(rootSetting)
                ? rootSetting
                : Path.Combine(environment.ContentRootPath, rootSetting));
            var filePath = Path.GetFullPath(Path.Combine(root, document.StorageKey));
            if (!filePath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || !File.Exists(filePath))
            {
                return Results.NotFound();
            }

            var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
            return Results.File(stream, document.ContentType, document.OriginalFileName);
        }).WithName("DownloadAuthorizedPrintFile");

        api.MapPost("/print-agent/jobs/{id:guid}/result", async (
            Guid id,
            PrintResultRequest result,
            HttpRequest request,
            IConfiguration configuration,
            PrintFlowDbContext database,
            CancellationToken cancellationToken) =>
        {
            if (!HasAgentKey(request, configuration))
            {
                return Results.Unauthorized();
            }

            var leaseToken = request.Headers["X-Print-Lease"].ToString();
            var job = await database.PrintingJobs
                .Include(x => x.Payment)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (job is null)
            {
                return Results.NotFound();
            }

            if (job.Status != PrintJobStatus.Processing
                || string.IsNullOrEmpty(job.LeaseToken)
                || !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(leaseToken),
                    Encoding.UTF8.GetBytes(job.LeaseToken)))
            {
                return Results.Conflict(new { title = "The print job lease is invalid or expired." });
            }

            if (job.Payment?.Status != PaymentStatus.Confirmed)
            {
                return Results.Conflict(new { title = "Only paid jobs can be reported as printed." });
            }

            if (string.IsNullOrWhiteSpace(result.ProviderName) || result.ProviderName.Length > 80)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["providerName"] = ["A provider name of 1–80 characters is required."]
                });
            }

            job.LeaseToken = null;
            job.LeaseExpiresAtUtc = null;
            job.UpdatedAtUtc = DateTime.UtcNow;
            if (result.Succeeded)
            {
                job.Status = PrintJobStatus.Completed;
                job.CompletionProvider = result.ProviderName;
                job.LastPrintError = null;
            }
            else
            {
                job.LastPrintError = string.IsNullOrWhiteSpace(result.Error)
                    ? "The print provider reported a failure."
                    : result.Error[..Math.Min(result.Error.Length, 1000)];
                job.Status = job.PrintAttempts < 3 ? PrintJobStatus.Queued : PrintJobStatus.Failed;
            }

            await database.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { job.Id, status = job.Status.ToString(), job.CompletionProvider });
        }).WithName("ReportPrintJobResult");

        return endpoints;
    }

    private static bool HasAgentKey(HttpRequest request, IConfiguration configuration)
    {
        var expected = configuration["PrintAgent:DeviceKey"];
        var provided = request.Headers["X-Print-Agent-Key"].ToString();
        return !string.IsNullOrEmpty(expected)
            && !string.IsNullOrEmpty(provided)
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(provided));
    }

    private static Dictionary<string, string[]> ValidateQuote(
        CreatePrintQuoteRequest quote,
        bool requireDocument)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(quote.CustomerName) || quote.CustomerName.Trim().Length > 120)
        {
            errors["customerName"] = ["Enter a name between 1 and 120 characters."];
        }

        if (string.IsNullOrWhiteSpace(quote.CustomerEmail)
            || quote.CustomerEmail.Length > 254
            || !MailAddress.TryCreate(quote.CustomerEmail.Trim(), out _))
        {
            errors["customerEmail"] = ["Enter a valid email address."];
        }

        if (requireDocument && quote.DocumentId == Guid.Empty)
        {
            errors["documentId"] = ["Upload a document before submitting the job."];
        }

        if (quote.PageCount is < 1 or > 500)
        {
            errors["pageCount"] = ["Page count must be between 1 and 500."];
        }

        if (quote.Copies is < 1 or > 100)
        {
            errors["copies"] = ["Copies must be between 1 and 100."];
        }

        if (!Enum.IsDefined(quote.PaperSize))
        {
            errors["paperSize"] = ["Select a supported paper size."];
        }

        if (!Enum.IsDefined(quote.Orientation))
        {
            errors["orientation"] = ["Select a supported orientation."];
        }

        return errors;
    }

    private static string Fingerprint(CreatePrintQuoteRequest request)
    {
        var canonical = string.Join('|',
            request.CustomerName.Trim(),
            request.CustomerEmail.Trim().ToLowerInvariant(),
            request.DocumentId,
            request.PageCount,
            request.Copies,
            request.IsColour,
            request.PaperSize,
            request.Duplex,
            request.Orientation);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static object ToJobReceipt(PrintingJob job) => new
    {
        job.Id,
        job.JobReference,
        status = job.Status.ToString(),
        paymentStatus = job.Payment?.Status.ToString() ?? PaymentStatus.Pending.ToString(),
        job.QuotedTotal,
        job.Currency,
        job.CreatedAtUtc
    };

    private static Dictionary<string, string[]> ValidatePricing(UpdatePricingRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Currency)
            || request.Currency.Trim().Length != 3
            || request.Currency.Trim().Any(character => !char.IsAsciiLetter(character)))
        {
            errors["currency"] = ["Currency must be a three-letter ISO-style code, such as TZS."];
        }

        var rates = new Dictionary<string, decimal>
        {
            ["blackAndWhitePageRate"] = request.BlackAndWhitePageRate,
            ["colourPageRate"] = request.ColourPageRate,
            ["paperSheetRate"] = request.PaperSheetRate,
            ["a3PaperSurcharge"] = request.A3PaperSurcharge,
            ["a5PaperDiscount"] = request.A5PaperDiscount,
            ["minimumOrderCharge"] = request.MinimumOrderCharge
        };
        foreach (var (name, value) in rates)
        {
            if (value is < 0 or > 1_000_000m)
            {
                errors[name] = ["Rate must be between 0 and 1,000,000."];
            }
        }

        if (request.TaxRate is < 0 or > 1)
        {
            errors["taxRate"] = ["Tax rate must be between 0 and 1 (0%–100%)."];
        }

        return errors;
    }
}
