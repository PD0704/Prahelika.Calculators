using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class LoanChartTests(SiteFixture site) : BrowserTest(site)
{
    [Fact]
    public async Task The_Loan_Charts_Draw_And_Survive_Theme_Changes()
    {
        var page = await OpenAsync("/Finance?calculation=Amortization", new() { ColorScheme = ColorScheme.Light });
        await page.Locator("#Amount").FillAsync("1000000");
        await page.Locator("#Rate").FillAsync("9");
        await page.Locator("#Months").FillAsync("240");
        await page.GetByRole(AriaRole.Button, new() { Name = "Calculate", Exact = true }).ClickAsync();

        await Expect(page.Locator("#balance-chart")).ToBeVisibleAsync();
        await Expect(page.Locator("#split-chart")).ToBeVisibleAsync();
        var box = await page.Locator("#balance-chart").BoundingBoxAsync();
        Assert.True(box is { Height: > 100 }, "The chart has no height, so it was not drawn.");

        // Light -> dark -> auto: the charts redraw each time (the 8.1 colour bug lived here).
        await page.Locator("#theme-toggle").ClickAsync();
        await page.Locator("#theme-toggle").ClickAsync();
        await page.Locator("#theme-toggle").ClickAsync();
        await Expect(page.Locator("#theme-toggle")).ToHaveTextAsync("Theme: Auto");

        Assert.Empty(Problems);
    }
}