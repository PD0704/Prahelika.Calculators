using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using Prahelika.Calculators.Core;
using Prahelika.Calculators.Core.Statistics;
using Prahelika.Calculators.Web.Pages;

namespace Prahelika.Calculators.Web.Tests.PageModels;

public class StatisticsModelTests
{
    private static StatisticsModel PageFor(Mock<IStatisticsCalculator> calculator) =>
        new(calculator.Object) { PageContext = new PageContext() };

    private static StatisticsSummary SummaryWith(IReadOnlyList<decimal> modes, decimal? sampleDeviation) =>
        new(Count: 3, Sum: 6m, Minimum: 1m, Maximum: 3m, Mean: 2m, Median: 2m,
            Modes: modes, PopulationStandardDeviation: 0.82m, SampleStandardDeviation: sampleDeviation);

    private static string Detail(StatisticsModel page, string label) =>
        page.Result!.Details.Single(detail => detail.Key == label).Value;

    [Fact]
    public void The_Typed_Numbers_Are_Parsed_And_Sent_To_The_Calculator()
    {
        var calculator = new Mock<IStatisticsCalculator>();
        calculator.Setup(c => c.Summarise(It.IsAny<IReadOnlyList<decimal>>()))
                  .Returns(CalcResult<StatisticsSummary>.Success(SummaryWith([], 1m)));
        var page = PageFor(calculator);
        page.Values = "1, 2\n3";

        page.OnPost();

        calculator.Verify(
            c => c.Summarise(It.Is<IReadOnlyList<decimal>>(values => values.SequenceEqual(new[] { 1m, 2m, 3m }))),
            Times.Once());
    }

    [Fact]
    public void The_Summary_Becomes_Labelled_Rows()
    {
        var calculator = new Mock<IStatisticsCalculator>();
        calculator.Setup(c => c.Summarise(It.IsAny<IReadOnlyList<decimal>>()))
                  .Returns(CalcResult<StatisticsSummary>.Success(SummaryWith([], 1m)));
        var page = PageFor(calculator);
        page.Values = "1 2 3";

        page.OnPost();

        Assert.Equal("2", Detail(page, "Mean"));
        Assert.Equal("3", Detail(page, "Count"));
        Assert.Equal("None (no value repeats)", Detail(page, "Mode"));
        Assert.Equal("1", Detail(page, "Standard deviation (sample)"));
        Assert.NotNull(page.Note);
    }

    [Fact]
    public void Several_Modes_Are_Listed_Together()
    {
        var calculator = new Mock<IStatisticsCalculator>();
        calculator.Setup(c => c.Summarise(It.IsAny<IReadOnlyList<decimal>>()))
                  .Returns(CalcResult<StatisticsSummary>.Success(SummaryWith([2m, 3m], 1m)));
        var page = PageFor(calculator);
        page.Values = "2 2 3 3";

        page.OnPost();

        Assert.Equal("2, 3", Detail(page, "Mode"));
    }

    [Fact]
    public void One_Number_Has_No_Sample_Deviation()
    {
        var calculator = new Mock<IStatisticsCalculator>();
        calculator.Setup(c => c.Summarise(It.IsAny<IReadOnlyList<decimal>>()))
                  .Returns(CalcResult<StatisticsSummary>.Success(SummaryWith([], null)));
        var page = PageFor(calculator);
        page.Values = "5";

        page.OnPost();

        Assert.Equal("Needs at least two numbers", Detail(page, "Standard deviation (sample)"));
    }

    [Fact]
    public void Text_That_Is_Not_A_Number_Never_Reaches_The_Calculator()
    {
        var calculator = new Mock<IStatisticsCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Values = "1, abc";

        page.OnPost();

        Assert.Equal("'abc' is not a number.", page.ErrorMessage);
        Assert.Null(page.Result);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Failed_Summary_Shows_The_Calculators_Message()
    {
        var calculator = new Mock<IStatisticsCalculator>();
        calculator.Setup(c => c.Summarise(It.IsAny<IReadOnlyList<decimal>>()))
                  .Returns(CalcResult<StatisticsSummary>.Failure(CalcError.InvalidInput, "Not enough numbers."));
        var page = PageFor(calculator);
        page.Values = "1";

        page.OnPost();

        Assert.Equal("Not enough numbers.", page.ErrorMessage);
        Assert.Null(page.Result);
    }
}