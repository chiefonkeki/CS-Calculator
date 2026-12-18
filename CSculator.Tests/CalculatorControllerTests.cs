using CSculator.Controllers;
using CSculator.Services;
using CSculator.Services.Discrete;
using CSculator.Services.Library;
using CSculator.Services.Logic;
using CSculator.Services.NumTheory;
using CSculator.Services.Programmer;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace CSculator.Tests;

public class CalculatorControllerTests
{
    private static CalculatorController NewController(
        ICalculator? calculator = null,
        ISetCalculator? sets = null) =>
        new(
            calculator ?? Mock.Of<ICalculator>(),
            sets ?? Mock.Of<ISetCalculator>(),
            Mock.Of<IProgrammerCalculator>(),
            Mock.Of<IDiscreteCalculator>(),
            Mock.Of<INumTheoryCalculator>(),
            Mock.Of<ILogicCalculator>(),
            Mock.Of<ITruthTableCalculator>());

    [Fact]
    public void Empty_expression_returns_error()
    {
        var controller = NewController();

        var json = Assert.IsType<JsonResult>(controller.Evaluate(expression: "   "));

        Assert.Contains("Please enter an expression.", json.Value!.ToString());
    }

    [Fact]
    public void Scientific_mode_delegates_to_calculator()
    {
        var calc = new Mock<ICalculator>();
        calc.Setup(c => c.Evaluate("2+3", AngleMode.Degrees)).Returns("5");
        var controller = NewController(calculator: calc.Object);

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "sci"));

        Assert.Contains("5", json.Value!.ToString());
        calc.Verify(c => c.Evaluate("2+3", AngleMode.Degrees), Times.Once);
    }

    [Fact]
    public void Unimplemented_mode_returns_not_supported()
    {
        var controller = NewController();

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "stats"));

        Assert.Contains("not implemented", json.Value!.ToString());
    }
}