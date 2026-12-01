using Microsoft.Playwright;

namespace Prahelika.Calculators.Web.BrowserTests;

[Collection(SiteCollection.Name)]
public class AccessibilityTests(SiteFixture site) : BrowserTest(site)
{
    [Fact]
    public async Task The_Skip_Link_Is_The_First_Tab_Stop_And_Moves_Focus_To_The_Main_Content()
    {
        var page = await OpenAsync("/Basic");

        await page.Keyboard.PressAsync("Tab");
        var skip = page.GetByRole(AriaRole.Link, new() { Name = "Skip to main content" });
        await Expect(skip).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator("#main")).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Basic")]
    [InlineData("/Scientific")]
    [InlineData("/Finance")]
    [InlineData("/India")]
    [InlineData("/Loans")]
    [InlineData("/Statistics")]
    [InlineData("/Units")]
    [InlineData("/Dates")]
    [InlineData("/Programmer")]
    public async Task A_Page_Loads_Without_Script_Or_Console_Errors(string path)
    {
        var page = await OpenAsync(path);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Empty(Problems);
    }
}