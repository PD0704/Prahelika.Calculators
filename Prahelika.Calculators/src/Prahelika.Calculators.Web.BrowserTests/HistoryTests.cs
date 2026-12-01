using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class HistoryTests(SiteFixture site) : BrowserTest(site)
{
    [Fact]
    public async Task A_Result_Is_Added_To_The_History_And_It_Can_Be_Cleared()
    {
        var page = await OpenAsync("/Basic");
        await PressAsync(page, "7", "divide", "2", "equals");

        await Expect(page.Locator("#history-count")).ToHaveTextAsync("1");

        await page.Locator("#history-toggle").ClickAsync();
        var items = page.Locator("#history-list li");
        await Expect(items).ToHaveCountAsync(1);
        await Expect(items).ToContainTextAsync("Basic calculator");
        await Expect(items).ToContainTextAsync("3.5");

        await page.Locator("#history-clear").ClickAsync();
        await Expect(items).ToHaveCountAsync(0);
        await Expect(page.Locator("#history-empty")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_History_Is_Kept_When_You_Move_To_Another_Page()
    {
        var page = await OpenAsync("/Basic");
        await PressAsync(page, "7", "divide", "2", "equals");
        await Expect(page.Locator("#history-count")).ToHaveTextAsync("1");

        await page.GotoAsync("/Statistics");

        await Expect(page.Locator("#history-count")).ToHaveTextAsync("1");
    }

    [Fact]
    public async Task Two_Different_Calculations_Make_Two_Entries()
    {
        var page = await OpenAsync("/Basic");
        await PressAsync(page, "7", "divide", "2", "equals");
        await Expect(page.Locator("#history-count")).ToHaveTextAsync("1");

        await page.GotoAsync("/Basic");
        await PressAsync(page, "8", "multiply", "2", "equals");

        await Expect(page.Locator("#history-count")).ToHaveTextAsync("2");
    }
}