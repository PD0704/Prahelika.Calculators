using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class ThemeTests(SiteFixture site) : BrowserTest(site)
{
    [Fact]
    public async Task Auto_Follows_A_Dark_Device()
    {
        var page = await OpenAsync("/Basic", new() { ColorScheme = ColorScheme.Dark });

        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "dark");
        await Expect(page.Locator("#theme-toggle")).ToHaveTextAsync("Theme: Auto");
    }

    [Fact]
    public async Task The_Button_Cycles_Auto_Light_Dark_And_Back()
    {
        var page = await OpenAsync("/Basic", new() { ColorScheme = ColorScheme.Light });
        var button = page.Locator("#theme-toggle");
        var html = page.Locator("html");

        await Expect(button).ToHaveTextAsync("Theme: Auto");

        await button.ClickAsync();
        await Expect(button).ToHaveTextAsync("Theme: Light");
        await Expect(html).ToHaveAttributeAsync("data-bs-theme", "light");

        await button.ClickAsync();
        await Expect(button).ToHaveTextAsync("Theme: Dark");
        await Expect(html).ToHaveAttributeAsync("data-bs-theme", "dark");

        await button.ClickAsync();
        await Expect(button).ToHaveTextAsync("Theme: Auto");
        await Expect(html).ToHaveAttributeAsync("data-bs-theme", "light");
    }

    [Fact]
    public async Task A_Chosen_Theme_Is_Remembered_On_Another_Page()
    {
        var page = await OpenAsync("/Basic", new() { ColorScheme = ColorScheme.Light });
        await page.Locator("#theme-toggle").ClickAsync();   // Light
        await page.Locator("#theme-toggle").ClickAsync();   // Dark

        await page.GotoAsync("/Finance");

        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "dark");
        await Expect(page.Locator("#theme-toggle")).ToHaveTextAsync("Theme: Dark");
    }

    [Fact]
    public async Task In_Auto_The_Page_Follows_The_Device_When_It_Changes()
    {
        var page = await OpenAsync("/Basic", new() { ColorScheme = ColorScheme.Light });
        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "light");

        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Dark });

        await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "dark");
    }
}