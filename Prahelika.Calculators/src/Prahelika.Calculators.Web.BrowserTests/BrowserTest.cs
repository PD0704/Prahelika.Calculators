using Microsoft.Playwright;
using static System.Net.Mime.MediaTypeNames;

namespace Prahelika.Calculators.Web.BrowserTests;

/// <summary>Base class: opens pages in a fresh browser context (like a new incognito window) and collects script errors.</summary>
public abstract class BrowserTest(SiteFixture site) : IAsyncLifetime
{
    private readonly List<IBrowserContext> _contexts = [];

    /// <summary>Console errors and uncaught script errors seen on the pages opened by this test.</summary>
    protected List<string> Problems { get; } = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.CloseAsync();
        }
    }

    protected async Task<IPage> OpenAsync(string path, BrowserNewContextOptions? options = null)
    {
        options ??= new BrowserNewContextOptions();
        options.BaseURL = site.BaseUrl;

        var context = await site.Browser.NewContextAsync(options);
        context.SetDefaultTimeout(15_000);
        _contexts.Add(context);

        var page = await context.NewPageAsync();
        page.Console += (_, message) =>
        {
            // The browser asks for a favicon on its own; the site has none, and that is not a bug.
            if (message.Type == "error" && !message.Location.Contains("favicon"))
            {
                Problems.Add($"Console error: {message.Text}");
            }
        };
        page.PageError += (_, error) => Problems.Add($"Script error: {error}");

        await page.GotoAsync(path);
        return page;
    }

    /// <summary>Taps keys on the Basic calculator's keypad, by their data-key name.</summary>
    protected static async Task PressAsync(IPage page, params string[] keys)
    {
        foreach (string key in keys)
        {
            await page.Locator($"[data-key='{key}']").ClickAsync();
        }
    }

    protected static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);
}