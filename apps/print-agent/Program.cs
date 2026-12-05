using PrintFlow.PrintAgent;

var builder = Host.CreateApplicationBuilder(args);
var apiBaseUrl = builder.Configuration["PrintAgent:ApiBaseUrl"] ?? "https://localhost:7157";
var deviceKey = builder.Configuration["PrintAgent:DeviceKey"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri)
    || apiUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException("PrintAgent:ApiBaseUrl must be an absolute HTTPS URL.");
}

if (string.IsNullOrWhiteSpace(deviceKey) || System.Text.Encoding.UTF8.GetByteCount(deviceKey) < 32)
{
    throw new InvalidOperationException(
        "Set PrintAgent:DeviceKey to the same random secret of at least 32 bytes configured in the API.");
}

builder.Services.AddHttpClient("PrintFlow", client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromMinutes(2);
});
builder.Services.AddSingleton<IPrintProvider, MockPrintProvider>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
