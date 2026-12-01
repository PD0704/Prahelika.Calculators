using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class KeypadTests(SiteFixture site) : BrowserTest(site)
{
    [Fact]
    public async Task Tapping_150_Times_20_Equals_Gives_3000()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "1", "5", "0", "multiply", "2", "0", "equals");

        await Expect(page.Locator("#result-card .display-6")).ToHaveTextAsync("3000");
        await Expect(page.Locator("#A")).ToHaveValueAsync("150");
        await Expect(page.Locator("#B")).ToHaveValueAsync("20");
    }

    [Fact]
    public async Task Tapping_7_Divide_2_Equals_Gives_3_Point_5()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "7", "divide", "2", "equals");

        await Expect(page.Locator("#result-card .display-6")).ToHaveTextAsync("3.5");
    }

    [Fact]
    public async Task The_Sign_Decimal_And_Backspace_Keys_Edit_The_Number()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "negate", "5", ".", "2", "5");
        await Expect(page.Locator("#A")).ToHaveValueAsync("-5.25");

        await PressAsync(page, ".");   // a second decimal point is ignored
        await Expect(page.Locator("#A")).ToHaveValueAsync("-5.25");

        await PressAsync(page, "backspace", "backspace");
        await Expect(page.Locator("#A")).ToHaveValueAsync("-5.");
    }

    [Fact]
    public async Task After_An_Operator_The_Keys_Fill_The_Second_Box_And_Mark_The_Operator()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "8", "subtract", "3");

        await Expect(page.Locator("#A")).ToHaveValueAsync("8");
        await Expect(page.Locator("#B")).ToHaveValueAsync("3");
        await Expect(page.Locator("#Operation option:checked")).ToHaveTextAsync("Subtract");
        await Expect(page.Locator("[data-key='subtract']")).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [Fact]
    public async Task Clear_Empties_Both_Boxes()
    {
        var page = await OpenAsync("/Basic");
        await PressAsync(page, "8", "add", "3");

        await PressAsync(page, "clear");

        await Expect(page.Locator("#A")).ToHaveValueAsync("");
        await Expect(page.Locator("#B")).ToHaveValueAsync("");
    }

    [Fact]
    public async Task The_Physical_Keyboard_Still_Works_And_Enter_Submits()
    {
        var page = await OpenAsync("/Basic");

        await page.Locator("#A").FillAsync("7");
        await page.Locator("#B").FillAsync("2");
        await page.Locator("#B").PressAsync("Enter");

        await Expect(page.Locator("#result-card .display-6")).ToHaveTextAsync("9");   // the default operation is Add
    }

    [Fact]
    public async Task After_Calculating_Focus_Moves_To_The_Result()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "7", "divide", "2", "equals");

        await Expect(page.Locator("#result-card")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task After_An_Error_Focus_Moves_To_The_Error()
    {
        var page = await OpenAsync("/Basic");

        await PressAsync(page, "5", "divide", "0", "equals");

        await Expect(page.Locator(".alert-danger")).ToBeVisibleAsync();
        await Expect(page.Locator(".alert-danger")).ToBeFocusedAsync();
    }
}