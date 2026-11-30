using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using Prahelika.Calculators.Core;
using Prahelika.Calculators.Core.Basic;
using Prahelika.Calculators.Web.Models;
using Prahelika.Calculators.Web.Pages;

namespace Prahelika.Calculators.Web.Tests.PageModels;

public class BasicModelTests
{
    private static BasicModel PageFor(Mock<IBasicCalculator> calculator) =>
        new(calculator.Object) { PageContext = new PageContext() };

    // A fake that answers 5 to every operation, whatever the numbers.
    private static Mock<IBasicCalculator> CalculatorThatReturnsFive()
    {
        var five = CalcResult<decimal>.Success(5m);
        var calculator = new Mock<IBasicCalculator>();
        calculator.Setup(c => c.Add(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        calculator.Setup(c => c.Subtract(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        calculator.Setup(c => c.Multiply(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        calculator.Setup(c => c.Divide(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        calculator.Setup(c => c.Modulo(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        calculator.Setup(c => c.Percentage(It.IsAny<decimal>(), It.IsAny<decimal>())).Returns(five);
        return calculator;
    }

    [Fact]
    public void Add_Sends_Both_Numbers_To_The_Calculator_And_Shows_The_Answer()
    {
        var calculator = new Mock<IBasicCalculator>();
        calculator.Setup(c => c.Add(2m, 3m)).Returns(CalcResult<decimal>.Success(5m));
        var page = PageFor(calculator);
        page.Operation = BasicOperation.Add;
        page.A = 2m;
        page.B = 3m;

        page.OnPost();

        Assert.Equal("5", page.Result!.Summary);
        Assert.Null(page.ErrorMessage);
        calculator.Verify(c => c.Add(2m, 3m), Times.Once());
        calculator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(BasicOperation.Add, "Add")]
    [InlineData(BasicOperation.Subtract, "Subtract")]
    [InlineData(BasicOperation.Multiply, "Multiply")]
    [InlineData(BasicOperation.Divide, "Divide")]
    [InlineData(BasicOperation.Modulo, "Modulo")]
    [InlineData(BasicOperation.Percentage, "Percentage")]
    public void Each_Operation_Calls_Exactly_Its_Own_Calculator_Method(BasicOperation operation, string expectedMethod)
    {
        var calculator = CalculatorThatReturnsFive();
        var page = PageFor(calculator);
        page.Operation = operation;
        page.A = 150m;
        page.B = 20m;

        page.OnPost();

        var call = Assert.Single(calculator.Invocations);   // exactly one call was made
        Assert.Equal(expectedMethod, call.Method.Name);
    }

    [Fact]
    public void Percentage_Means_B_Percent_Of_A_So_The_Value_Goes_First()
    {
        var calculator = CalculatorThatReturnsFive();
        var page = PageFor(calculator);
        page.Operation = BasicOperation.Percentage;
        page.A = 150m;
        page.B = 20m;

        page.OnPost();

        calculator.Verify(c => c.Percentage(150m, 20m), Times.Once());   // "20% of 150", not "150% of 20"
    }

    [Fact]
    public void A_Failed_Calculation_Becomes_The_Error_Message_And_Hides_The_Result()
    {
        var calculator = new Mock<IBasicCalculator>();
        calculator.Setup(c => c.Divide(10m, 0m))
                  .Returns(CalcResult<decimal>.Failure(CalcError.DivisionByZero, "Cannot divide by zero."));
        var page = PageFor(calculator);
        page.Operation = BasicOperation.Divide;
        page.A = 10m;
        page.B = 0m;

        page.OnPost();

        Assert.Equal("Cannot divide by zero.", page.ErrorMessage);
        Assert.Null(page.Result);
    }

    [Fact]
    public void A_Failure_Without_A_Message_Gets_A_Generic_One()
    {
        var calculator = new Mock<IBasicCalculator>();
        calculator.Setup(c => c.Add(It.IsAny<decimal>(), It.IsAny<decimal>()))
                  .Returns(CalcResult<decimal>.Failure(CalcError.Overflow, ""));
        var page = PageFor(calculator);
        page.Operation = BasicOperation.Add;
        page.A = 1m;
        page.B = 1m;

        page.OnPost();

        Assert.Equal("That calculation could not be done.", page.ErrorMessage);
    }

    [Fact]
    public void A_Missing_Number_Never_Reaches_The_Calculator()
    {
        // Strict: with no setups, ANY call to the calculator would throw.
        var calculator = new Mock<IBasicCalculator>(MockBehavior.Strict);
        var page = new BasicModel(calculator.Object) { PageContext = new PageContext(), A = 5m, B = null };

        page.OnPost();

        Assert.Equal("Please enter both numbers.", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void Invalid_Input_Never_Reaches_The_Calculator()
    {
        var calculator = new Mock<IBasicCalculator>(MockBehavior.Strict);
        var page = new BasicModel(calculator.Object) { PageContext = new PageContext() };
        page.ModelState.AddModelError("A", "Not a number.");

        page.OnPost();

        Assert.Equal("Please enter valid numbers.", page.ErrorMessage);
        calculator.VerifyNoOtherCalls();
    }

    [Fact]
    public void An_Unknown_Operation_Is_A_Programmer_Error_And_Throws()
    {
        var page = PageFor(CalculatorThatReturnsFive());
        page.Operation = (BasicOperation)99;
        page.A = 1m;
        page.B = 1m;

        Assert.Throws<InvalidOperationException>(() => page.OnPost());
    }
}