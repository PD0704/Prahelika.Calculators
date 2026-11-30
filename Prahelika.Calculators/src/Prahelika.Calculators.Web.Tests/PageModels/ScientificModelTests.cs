using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using Prahelika.Calculators.Core;
using Prahelika.Calculators.Core.Scientific;
using Prahelika.Calculators.Web.Models;
using Prahelika.Calculators.Web.Pages;

namespace Prahelika.Calculators.Web.Tests.PageModels;

public class ScientificModelTests
{
    private static ScientificModel PageFor(Mock<IScientificCalculator> calculator) =>
        new(calculator.Object) { PageContext = new PageContext() };

    [Fact]
    public void Log_Passes_The_Value_And_Then_The_Base()
    {
        var calculator = new Mock<IScientificCalculator>();
        calculator.Setup(c => c.Log(100d, 10d)).Returns(CalcResult<double>.Success(2d));
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Log;
        page.X = 100;
        page.Y = 10;

        page.OnPost();

        Assert.Equal("2", page.Result!.Summary);
        calculator.Verify(c => c.Log(100d, 10d), Times.Once());
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Whole_Root_Degree_Is_Passed_As_An_Integer()
    {
        var calculator = new Mock<IScientificCalculator>();
        calculator.Setup(c => c.NthRoot(27d, 3)).Returns(CalcResult<double>.Success(3d));
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.NthRoot;
        page.X = 27;
        page.Y = 3;

        page.OnPost();

        calculator.Verify(c => c.NthRoot(27d, 3), Times.Once());
    }

    [Fact]
    public void A_Fractional_Root_Degree_Is_Rejected_Before_The_Calculator()
    {
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.NthRoot;
        page.X = 27;
        page.Y = 2.5;

        page.OnPost();

        Assert.Equal("The root (Y) must be a whole number, for example 3 for a cube root.", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void An_Operation_That_Needs_Y_Asks_For_It()
    {
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Power;
        page.X = 2;
        page.Y = null;

        page.OnPost();

        Assert.Equal("This operation also needs the second value (Y).", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Missing_X_Asks_For_It()
    {
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.SquareRoot;

        page.OnPost();

        Assert.Equal("Please enter the value (X).", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void A_Whole_Number_Factorial_Is_Passed_As_An_Integer()
    {
        var calculator = new Mock<IScientificCalculator>();
        calculator.Setup(c => c.Factorial(5)).Returns(CalcResult<double>.Success(120d));
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Factorial;
        page.X = 5;

        page.OnPost();

        Assert.Equal("120", page.Result!.Summary);
        calculator.Verify(c => c.Factorial(5), Times.Once());
    }

    [Fact]
    public void A_Fractional_Factorial_Is_Rejected_Before_The_Calculator()
    {
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Factorial;
        page.X = 4.5;

        page.OnPost();

        Assert.Equal("Factorial needs a whole number.", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void Trigonometry_Uses_The_Unit_The_User_Picked_Not_The_Injected_Calculator()
    {
        // The page builds its own calculator for the chosen unit, so the injected one must stay untouched.
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Sin;
        page.X = 90;
        page.Unit = AngleUnit.Degrees;

        page.OnPost();

        Assert.Null(page.ErrorMessage);
        Assert.NotNull(page.Result);
        Assert.Equal("The angle was treated as degrees.", page.Note);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void An_Inverse_Trigonometry_Note_Says_The_Result_Is_An_Angle()
    {
        var calculator = new Mock<IScientificCalculator>(MockBehavior.Strict);
        var page = PageFor(calculator);
        page.Operation = ScientificOperation.Asin;
        page.X = 0.5;
        page.Unit = AngleUnit.Radians;

        page.OnPost();

        Assert.Equal("The result is an angle in radians.", page.Note);
    }
}