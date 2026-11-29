using Prahelika.Calculators.Web.Models;

namespace Prahelika.Calculators.Web.Tests;

public class ResultViewMoneyTests
{
    [Fact]
    public void A_Money_Result_Is_Marked_As_Money()
    {
        Assert.True(ResultView.From(1234.5m, money: true).IsMoney);
        Assert.True(ResultView.From(new { Amount = 1234.5m }, money: true).IsMoney);
    }

    [Fact]
    public void A_Plain_Result_Is_Not_Marked_As_Money()
    {
        Assert.False(ResultView.From(3.5m, money: false).IsMoney);
        Assert.False(new ResultView().IsMoney);
    }
}