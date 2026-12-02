using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class ResultToolsTests(SiteFixture site) : BrowserTest(site)
{
    private static readonly Regex Indian = new(@"^\d{1,2}(,\d{2})*,\d{3}\.\d{2}$");          // 8,88,487.88
    private static readonly Regex International = new(@"^\d{1,3}(,\d{3})+\.\d{2}$");        // 888,487.88
    private static readonly Regex NoGrouping = new(@"^\d+\.\d{2}$");                        // 888487.88

    private static async Task CalculateEmiAsync(IPage page)
    {
        await page.GotoAsync("/Finance?calculation=Emi");
        await page.Locator("#Amount").FillAsync("10000000");
        await page.Locator("#Rate").FillAsync("12");
        await page.Locator("#Months").FillAsync("12");
        await page.GetByRole(AriaRole.Button, new() { Name = "Calculate", Exact = true }).ClickAsync();

        // result-tools.js shows these first, then attaches its listeners. Wait for it, so tests never outrun the script.
        await Expect(page.Locator("#result-tools")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_Copy_Button_Puts_The_Result_On_The_Clipboard()
    {
        var page = await OpenAsync("/Basic", new() { Permissions = ["clipboard-read", "clipboard-write"] });
        await PressAsync(page, "7", "divide", "2", "equals");

        await page.Locator("#copy-result").ClickAsync();

        await Expect(page.Locator("#copy-result")).ToHaveTextAsync("Copied!");
        Assert.Equal("3.5", await page.EvaluateAsync<string>("navigator.clipboard.readText()"));
    }

    [Fact]
    public async Task A_Plain_Result_Has_No_Digits_Menu()
    {
        var page = await OpenAsync("/Basic");
        await PressAsync(page, "7", "divide", "2", "equals");

        await Expect(page.Locator("#result-card")).ToBeVisibleAsync();
        await Expect(page.Locator("#grouping-select")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task An_Amount_Can_Be_Shown_Indian_International_Or_Plain()
    {
        var page = await OpenAsync("/Basic");
        await CalculateEmiAsync(page);
        var payment = page.Locator("#result-card dt:has-text('Monthly Payment') + dd");

        await Expect(payment).ToHaveTextAsync(Indian);   // Indian is the default

        await page.Locator("#grouping-select").SelectOptionAsync("international");
        await Expect(payment).ToHaveTextAsync(International);

        await page.Locator("#grouping-select").SelectOptionAsync("none");
        await Expect(payment).ToHaveTextAsync(NoGrouping);

        await page.Locator("#grouping-select").SelectOptionAsync("indian");
        await Expect(payment).ToHaveTextAsync(Indian);
    }

    [Fact]
    public async Task The_Digits_Choice_Is_Remembered_For_The_Next_Calculation()
    {
        var page = await OpenAsync("/Basic");
        await CalculateEmiAsync(page);
        await page.Locator("#grouping-select").SelectOptionAsync("none");

        await CalculateEmiAsync(page);   // a brand new page load

        await Expect(page.Locator("#grouping-select")).ToHaveValueAsync("none");
        await Expect(page.Locator("#result-card dt:has-text('Monthly Payment') + dd")).ToHaveTextAsync(NoGrouping);
    }
}