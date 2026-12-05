using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrintFlow.PrintAgent;

public sealed class Worker(
    IHttpClientFactory clients,
    IPrintProvider printProvider,
    IConfiguration configuration,
    ILogger<Worker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(5);
    private readonly string _deviceKey = configuration["PrintAgent:DeviceKey"]
        ?? throw new InvalidOperationException("PrintAgent:DeviceKey is required.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var client = clients.CreateClient("PrintFlow");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await ClaimNextJobAsync(client, stoppingToken);
                if (job is null)
                {
                    await Task.Delay(IdleDelay, stoppingToken);
                    continue;
                }

                await ProcessJobAsync(client, job, stoppingToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "PrintFlow API request failed; retrying after a short delay.");
                await Task.Delay(IdleDelay, stoppingToken);
            }
            catch (JsonException exception)
            {
                logger.LogError(exception, "PrintFlow API returned an invalid job response.");
                await Task.Delay(IdleDelay, stoppingToken);
            }
        }
    }

    private async Task<ClaimedPrintJob?> ClaimNextJobAsync(
        HttpClient client,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/print-agent/jobs/claim");
        request.Headers.Add("X-Print-Agent-Key", _deviceKey);
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClaimedPrintJob>(
            cancellationToken: cancellationToken)
            ?? throw new JsonException("PrintFlow returned an empty claimed-job response.");
    }

    private async Task ProcessJobAsync(
        HttpClient client,
        ClaimedPrintJob job,
        CancellationToken cancellationToken)
    {
        PrintProviderResult outcome;
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/print-agent/jobs/{job.DocumentId}/document");
            request.Headers.Add("X-Print-Agent-Key", _deviceKey);
            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var document = await response.Content.ReadAsStreamAsync(cancellationToken);
            outcome = await printProvider.PrintAsync(job, document, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Could not retrieve file for job {JobId}.", job.Id);
            outcome = new PrintProviderResult(false, printProvider.Name, exception.Message);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not read the file for job {JobId}.", job.Id);
            outcome = new PrintProviderResult(false, printProvider.Name, exception.Message);
        }

        using var resultRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/print-agent/jobs/{job.Id}/result")
        {
            Content = JsonContent.Create(new PrintResultRequest(
                outcome.Succeeded,
                outcome.ProviderName,
                outcome.Error))
        };
        resultRequest.Headers.Add("X-Print-Agent-Key", _deviceKey);
        resultRequest.Headers.Add("X-Print-Lease", job.LeaseToken);
        using var resultResponse = await client.SendAsync(resultRequest, cancellationToken);
        resultResponse.EnsureSuccessStatusCode();

        if (outcome.Succeeded)
        {
            logger.LogInformation(
                "Job {JobReference} completed with provider {Provider}. {ProviderMessage}",
                job.JobReference,
                outcome.ProviderName,
                outcome.Error);
        }
        else
        {
            logger.LogWarning(
                "Job {JobReference} failed with provider {Provider}: {Error}",
                job.JobReference,
                outcome.ProviderName,
                outcome.Error);
        }
    }
}

public interface IPrintProvider
{
    string Name { get; }
    Task<PrintProviderResult> PrintAsync(
        ClaimedPrintJob job,
        Stream document,
        CancellationToken cancellationToken);
}

public sealed class MockPrintProvider(ILogger<MockPrintProvider> logger) : IPrintProvider
{
    private readonly ConcurrentDictionary<Guid, byte> _completedJobs = new();
    public string Name => "Mock";

    public async Task<PrintProviderResult> PrintAsync(
        ClaimedPrintJob job,
        Stream document,
        CancellationToken cancellationToken)
    {
        if (_completedJobs.ContainsKey(job.Id))
        {
            return new PrintProviderResult(
                true,
                Name,
                "Already simulated in this agent process; no physical printer was used.");
        }

        await document.CopyToAsync(Stream.Null, cancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(750), cancellationToken);
        _completedJobs.TryAdd(job.Id, 0);
        const string message = "Simulated print completed; no physical printer was used.";
        logger.LogInformation(
            "Mock Print Provider simulated job {JobReference} ({Copies} copies, {PaperSize}).",
            job.JobReference,
            job.Copies,
            job.PaperSize);
        return new PrintProviderResult(true, Name, message);
    }
}

public sealed record ClaimedPrintJob(
    Guid Id,
    string JobReference,
    string LeaseToken,
    Guid DocumentId,
    int PageCount,
    int Copies,
    bool IsColour,
    string PaperSize,
    bool Duplex,
    string Orientation,
    int Attempt);

public sealed record PrintProviderResult(bool Succeeded, string ProviderName, string? Error);
public sealed record PrintResultRequest(bool Succeeded, string ProviderName, string? Error);
