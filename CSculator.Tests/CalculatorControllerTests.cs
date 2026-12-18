using CSculator.Controllers;
using CSculator.Services;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using CSculator.Services.Discrete;
using CSculator.Services.NumTheory;
using CSculator.Services.Logic;

namespace CSculator.Tests;

public class CalculatorControllerTests
{
    [Fact]
    public void Empty_expression_returns_error()
    {
        var controller = new CalculatorController(Mock.Of<ICalculator>(), Mock.Of<ISetCalculator>(), Mock.Of<IDiscreteCalculator>(), Mock.Of<INumTheoryCalculator>(), Mock.Of<ILogicCalculator>(), Mock.Of<ITruthTableCalculator>(), Mock.Of<IBooleanCalculator>());

        var json = Assert.IsType<JsonResult>(controller.Evaluate(expression: "   "));

        Assert.Contains("Please enter an expression.", json.Value!.ToString());
    }

    [Fact]
    public void Scientific_mode_delegates_to_calculator()
    {
        var calc = new Mock<ICalculator>();
        calc.Setup(c => c.Evaluate("2+3")).Returns("5");
        var setCalc = new Mock<ISetCalculator>();
        var discreteCalc = new Mock<IDiscreteCalculator>();
        var numTheoryCalc = new Mock<INumTheoryCalculator>();
        var logicCalc = new Mock<ILogicCalculator>();
        var truthTableCalc = new Mock<ITruthTableCalculator>();
        var booleanCalc = new Mock<IBooleanCalculator>();
        var controller = new CalculatorController(calc.Object, setCalc.Object, discreteCalc.Object, numTheoryCalc.Object, logicCalc.Object, truthTableCalc.Object, booleanCalc.Object);

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "sci"));

        Assert.Contains("5", json.Value!.ToString());
        calc.Verify(c => c.Evaluate("2+3"), Times.Once);
    }

    [Fact]
    public void Unimplemented_mode_returns_not_supported()
    {
        var controller = new CalculatorController(Mock.Of<ICalculator>(), Mock.Of<ISetCalculator>(), Mock.Of<IDiscreteCalculator>(), Mock.Of<INumTheoryCalculator>(), Mock.Of<ILogicCalculator>(), Mock.Of<ITruthTableCalculator>(), Mock.Of<IBooleanCalculator>());

        var json = Assert.IsType<JsonResult>(controller.Evaluate("2+3", mode: "stats"));

        Assert.Contains("not implemented", json.Value!.ToString());
    }
}