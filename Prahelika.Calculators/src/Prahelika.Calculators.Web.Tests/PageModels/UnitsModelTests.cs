using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using Prahelika.Calculators.Core;
using Prahelika.Calculators.Core.Units;
using Prahelika.Calculators.Web.Pages;

namespace Prahelika.Calculators.Web.Tests.PageModels;

public class UnitsModelTests
{
    private static UnitsModel PageFor(Mock<IUnitConverter> converter) =>
        new(converter.Object) { PageContext = new PageContext() };

    [Fact]
    public void A_New_Page_Starts_With_The_First_Two_Units_Of_The_Category()
    {
        var converter = new Mock<IUnitConverter>();
        converter.Setup(c => c.UnitsIn(UnitCategory.Length))
                 .Returns([MeasurementUnit.Millimetre, MeasurementUnit.Centimetre, MeasurementUnit.Metre]);
        var page = PageFor(converter);
        page.Category = UnitCategory.Length;

        page.OnGet();

        Assert.Equal(MeasurementUnit.Millimetre, page.From);
        Assert.Equal(MeasurementUnit.Centimetre, page.To);
    }

    [Fact]
    public void A_Conversion_Sends_The_Value_And_Both_Units_And_Explains_The_Answer()
    {
        var converter = new Mock<IUnitConverter>();
        converter.Setup(c => c.Convert(1m, MeasurementUnit.Mile, MeasurementUnit.Kilometre))
                 .Returns(CalcResult<decimal>.Success(1.609344m));
        var page = PageFor(converter);
        page.Value = 1m;
        page.From = MeasurementUnit.Mile;
        page.To = MeasurementUnit.Kilometre;

        page.OnPost();

        Assert.Null(page.ErrorMessage);
        Assert.Contains("1.609344", page.Note);
        converter.Verify(c => c.Convert(1m, MeasurementUnit.Mile, MeasurementUnit.Kilometre), Times.Once());
    }

    [Fact]
    public void A_Missing_Unit_Never_Reaches_The_Converter()
    {
        var converter = new Mock<IUnitConverter>(MockBehavior.Strict);
        var page = PageFor(converter);
        page.Value = 1m;
        page.From = MeasurementUnit.Mile;
        page.To = null;

        page.OnPost();

        Assert.Equal("Please choose both units.", page.ErrorMessage);
        converter.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Missing_Value_Never_Reaches_The_Converter()
    {
        var converter = new Mock<IUnitConverter>(MockBehavior.Strict);
        var page = PageFor(converter);
        page.From = MeasurementUnit.Mile;
        page.To = MeasurementUnit.Kilometre;

        page.OnPost();

        Assert.Equal("Please enter the value to convert.", page.ErrorMessage);
        converter.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Failed_Conversion_Shows_The_Message_And_No_Note()
    {
        var converter = new Mock<IUnitConverter>();
        converter.Setup(c => c.Convert(It.IsAny<decimal>(), It.IsAny<MeasurementUnit>(), It.IsAny<MeasurementUnit>()))
                 .Returns(CalcResult<decimal>.Failure(CalcError.InvalidInput, "Below absolute zero."));
        var page = PageFor(converter);
        page.Value = -500m;
        page.From = MeasurementUnit.Celsius;
        page.To = MeasurementUnit.Kelvin;

        page.OnPost();

        Assert.Equal("Below absolute zero.", page.ErrorMessage);
        Assert.Null(page.Note);
    }
}