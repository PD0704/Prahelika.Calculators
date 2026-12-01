using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

/// <summary>Starts the real website on a free port, and one headless Chromium. Shared by all browser tests.</summary>
public sealed class SiteFixture : IAsyncLifetime
{
    private WebApplicationFactory<Program>? _factory;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;

    public string BaseUrl { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        // Ask the operating system for a free port.
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        _factory = new WebApplicationFactory<Program>();
        _factory.UseKestrel(port);   // a real server a browser can reach, not the in-memory TestServer
        _factory.StartServer();
        BaseUrl = $"http://localhost:{port}";

        // How long Expect(...) keeps retrying before it fails.
        Assertions.SetDefaultExpectTimeout(10_000);

        _playwright = await Playwright.CreateAsync();
        try
        {
            Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        }
        catch (PlaywrightException exception)
        {
            throw new InvalidOperationException(
                "Chromium is not installed for Playwright. Build the solution, then run "
                + "'pwsh bin/Debug/net10.0/playwright.ps1 install chromium' in the BrowserTests project folder.",
                exception);
        }
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.CloseAsync();
        }

        _playwright?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class SiteCollection : ICollectionFixture<SiteFixture>
{
    public const string Name = "site";
}