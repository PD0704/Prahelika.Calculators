using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace Prahelika.Calculators.Api.Tests;

public class ApiHardeningTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    // The same API, but allowing only this many calculator requests per minute for each client.
    private WebApplicationFactory<Program> WithLimit(int limit) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = limit.ToString(),
                ["RateLimiting:WindowSeconds"] = "60"
            })));

    // A request that looks like it came from this client address, the way it arrives behind a proxy.
    private static Task<HttpResponseMessage> GetAsClientAsync(HttpClient client, string url, string clientAddress)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("X-Forwarded-For", clientAddress);
        return client.SendAsync(request);
    }

    // ---- Health check ----

    [Fact]
    public async Task The_Health_Check_Says_Healthy()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_Health_Check_Is_Not_Part_Of_The_Api_Description()
    {
        var client = factory.CreateClient();

        string json = await client.GetStringAsync("/openapi/v1.json");

        Assert.DoesNotContain("/health", json);
    }

    // ---- Rate limiting ----

    [Fact]
    public async Task After_The_Limit_The_Api_Answers_429_With_A_Problem_And_Retry_After()
    {
        var client = WithLimit(3).CreateClient();

        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/units")).StatusCode);
        }

        var limited = await client.GetAsync("/api/units");

        await ProblemAssert.AssertProblemAsync(limited, HttpStatusCode.TooManyRequests);
        using var document = JsonDocument.Parse(await limited.Content.ReadAsStringAsync());
        Assert.Equal("RateLimited", document.RootElement.GetProperty("code").GetString());

        Assert.True(limited.Headers.TryGetValues("Retry-After", out var values), "There is no Retry-After header.");
        Assert.InRange(int.Parse(values!.Single()), 1, 60);
    }

    [Fact]
    public async Task Each_Client_Address_Has_Its_Own_Limit()
    {
        var client = WithLimit(3).CreateClient();

        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await GetAsClientAsync(client, "/api/units", "203.0.113.1")).StatusCode);
        }

        var firstClientAgain = await GetAsClientAsync(client, "/api/units", "203.0.113.1");
        var secondClient = await GetAsClientAsync(client, "/api/units", "203.0.113.2");

        Assert.Equal(HttpStatusCode.TooManyRequests, firstClientAgain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondClient.StatusCode);
    }

    [Fact]
    public async Task The_Health_Check_And_The_Api_Description_Are_Never_Limited()
    {
        var client = WithLimit(1).CreateClient();

        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        }
    }

    // ---- Request logging ----

    [Fact]
    public async Task A_Request_Is_Logged_With_Its_Path_And_Status_But_Never_Its_Query_String()
    {
        var logs = new CapturingLoggerProvider();
        var client = factory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)))
                            .CreateClient();

        await client.GetAsync("/health");   // not logged: Render calls it all the time
        var response = await client.GetAsync("/api/dates/age?birthDate=1998-04-07&asOf=2026-11-26");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The log line is written just after the response is sent, so give it a moment.
        string? entry = null;
        for (int attempt = 0; attempt < 30 && entry is null; attempt++)
        {
            entry = logs.Messages("Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware")
                        .FirstOrDefault(message => message.Contains("/api/dates/age"));
            if (entry is null)
            {
                await Task.Delay(100);
            }
        }

        Assert.NotNull(entry);
        Assert.Contains("200", entry);
        Assert.DoesNotContain("1998-04-07", entry);   // a birth date is personal data
        Assert.DoesNotContain("/health", string.Join("\n", logs.Messages("Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware")));
    }

    // A tiny logger that remembers what it is given, so a test can look at the log.
    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<(string Category, string Message)> _entries = [];

        public IEnumerable<string> Messages(string category)
        {
            lock (_entries)
            {
                return _entries.Where(entry => entry.Category == category).Select(entry => entry.Message).ToList();
            }
        }

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _entries);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(string category, List<(string Category, string Message)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                lock (entries)
                {
                    entries.Add((category, formatter(state, exception)));
                }
            }
        }
    }
}