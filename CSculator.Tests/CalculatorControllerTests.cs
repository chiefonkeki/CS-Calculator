using CSculator.Controllers;
using CSculator.Services;
using CSculator.Services.Library;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace CSculator.Tests;

public class CalculatorControllerTests
{
    [Fact]
    public void Empty_expression_returns_error()
    {
        var controller = new CalculatorController(Mock.Of<ICalculator>(), Mock.Of<ISetCalculator>());

        var json = Assert.IsType<JsonResult>(controller.Evaluate(expression: "   "));

        Assert.Contains("Please enter an expression.", json.Value!.ToString());
    }

    [Fact]
    public void Scientific_mode_delegates_to_calculator()
    {
        var calc = new Mock<ICalculator>();
        calc.Setup(c => c.Evaluate("2+3", AngleMode.Degrees)).Returns("5");
        var controller = new CalculatorController(calc.Object, Mock.Of<ISetCalculator>());

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "sci"));

        Assert.Contains("5", json.Value!.ToString());
        calc.Verify(c => c.Evaluate("2+3", AngleMode.Degrees), Times.Once);
    }

    [Fact]
    public void Unimplemented_mode_returns_not_supported()
    {
        var controller = new CalculatorController(Mock.Of<ICalculator>(), Mock.Of<ISetCalculator>());

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "stats"));

        Assert.Contains("not implemented", json.Value!.ToString());
    }
}