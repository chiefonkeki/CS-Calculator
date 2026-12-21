using System.Text.Json;
using CSculator.Controllers;
using CSculator.Services;
using CSculator.Services.Discrete;
using CSculator.Services.Library;
using CSculator.Services.Logic;
using CSculator.Services.NumTheory;
using CSculator.Services.Programmer;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CSculator.Tests;

public class CalculatorControllerTests
{
    private static CalculatorController NewController(
        Mock<ICalculator>? calculator = null,
        Mock<ISetCalculator>? sets = null,
        Mock<IProgrammerCalculator>? programmer = null,
        Mock<IDiscreteCalculator>? discrete = null,
        Mock<INumTheoryCalculator>? numTheory = null,
        Mock<ILogicCalculator>? logic = null,
        Mock<ITruthTableCalculator>? truthTable = null,
        Mock<ILogicCircuitService>? circuit = null,
        Mock<ILogger<CalculatorController>>? logger = null) =>
        new(
            (calculator ?? new Mock<ICalculator>(MockBehavior.Strict)).Object,
            (sets ?? new Mock<ISetCalculator>(MockBehavior.Strict)).Object,
            (programmer ?? new Mock<IProgrammerCalculator>(MockBehavior.Strict)).Object,
            (discrete ?? new Mock<IDiscreteCalculator>(MockBehavior.Strict)).Object,
            (numTheory ?? new Mock<INumTheoryCalculator>(MockBehavior.Strict)).Object,
            (logic ?? new Mock<ILogicCalculator>(MockBehavior.Strict)).Object,
            (truthTable ?? new Mock<ITruthTableCalculator>(MockBehavior.Strict)).Object,
            (circuit ?? new Mock<ILogicCircuitService>(MockBehavior.Strict)).Object,
            (logger ?? new Mock<ILogger<CalculatorController>>()).Object);

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonElement ParseJson(IActionResult actionResult)
    {
        var json = Assert.IsType<JsonResult>(actionResult);
        return JsonSerializer.SerializeToElement(json.Value, WebJson);
    }

    [Fact]
    public void Empty_expression_returns_error()
    {
        var controller = NewController();

        var body = ParseJson(controller.Evaluate(expression: "   "));

        Assert.Equal("0", body.GetProperty("result").GetString());
        Assert.Equal("Please enter an expression.", body.GetProperty("error").GetString());
    }

    [Fact]
    public void Scientific_mode_delegates_to_calculator_and_passes_angle()
    {
        var calc = new Mock<ICalculator>(MockBehavior.Strict);
        calc.Setup(c => c.Evaluate("sin(90)", AngleMode.Degrees)).Returns("1");
        calc.Setup(c => c.Evaluate("sin(90)", AngleMode.Radians)).Returns("0.893996663601");
        var controller = NewController(calculator: calc);

        var degBody = ParseJson(controller.Evaluate("sin(90)", mode: "sci", angle: "deg"));
        var radBody = ParseJson(controller.Evaluate("sin(90)", mode: "sci", angle: "rad"));

        Assert.Equal("1", degBody.GetProperty("result").GetString());
        Assert.Equal(JsonValueKind.Null, degBody.GetProperty("error").ValueKind);
        Assert.Equal("0.893996663601", radBody.GetProperty("result").GetString());
        calc.VerifyAll();
    }

    [Theory]
    [InlineData("SCI")]
    [InlineData("Sci")]
    public void Mode_matching_is_case_insensitive(string mode)
    {
        var calc = new Mock<ICalculator>(MockBehavior.Strict);
        calc.Setup(c => c.Evaluate("2+3", AngleMode.Degrees)).Returns("5");
        var controller = NewController(calculator: calc);

        var body = ParseJson(controller.Evaluate("2+3", mode: mode));

        Assert.Equal("5", body.GetProperty("result").GetString());
        calc.VerifyAll();
    }

    [Fact]
    public void Sets_mode_delegates_to_set_calculator()
    {
        var sets = new Mock<ISetCalculator>(MockBehavior.Strict);
        sets.Setup(s => s.Evaluate("{1}∪{2}")).Returns("{1,2}");
        var controller = NewController(sets: sets);

        var body = ParseJson(controller.Evaluate("{1}∪{2}", mode: "SeTs"));

        Assert.Equal("{1,2}", body.GetProperty("result").GetString());
        sets.VerifyAll();
    }

    [Theory]
    [InlineData("base")]
    [InlineData("dec")]
    [InlineData("bin")]
    [InlineData("oct")]
    [InlineData("hex")]
    public void Programmer_modes_delegate_to_programmer_calculator(string mode)
    {
        var prog = new Mock<IProgrammerCalculator>(MockBehavior.Strict);
        var bases = new Dictionary<string, string> { ["dec"] = "255", ["hex"] = "FF" };
        prog.Setup(p => p.Evaluate("0xFF", mode.ToLowerInvariant(), 64, true))
            .Returns(new ProgrammerResult("255", bases, new[] { "step 1" }));
        var controller = NewController(programmer: prog);

        var body = ParseJson(controller.Evaluate("0xFF", mode: mode, steps: true));

        Assert.Equal("255", body.GetProperty("result").GetString());
        Assert.Equal("FF", body.GetProperty("bases").GetProperty("hex").GetString());
        Assert.Equal("step 1", body.GetProperty("steps")[0].GetString());
        prog.VerifyAll();
    }

    [Fact]
    public void Discrete_numtheory_logic_and_truth_modes_route_correctly()
    {
        var disc = new Mock<IDiscreteCalculator>(MockBehavior.Strict);
        disc.Setup(d => d.EvaluateWithSteps("5!")).Returns(new DiscreteResult("120", ["5! = 120"]));

        var nt = new Mock<INumTheoryCalculator>(MockBehavior.Strict);
        nt.Setup(n => n.EvaluateWithSteps("gcd(12,8)")).Returns(new NumTheoryResult("4", ["gcd = 4"]));

        var logic = new Mock<ILogicCalculator>(MockBehavior.Strict);
        logic.Setup(l => l.EvaluateWithSteps("T ∧ F")).Returns(new LogicResult("False", ["T ∧ F = False"]));

        var truth = new Mock<ITruthTableCalculator>(MockBehavior.Strict);
        truth.Setup(t => t.Build("p ∧ q"))
            .Returns(new TruthTableResult(new TruthTable(["p", "q", "p ∧ q"], [["0", "0", "0"]]), null, ["row 1"]));

        var controller = NewController(discrete: disc, numTheory: nt, logic: logic, truthTable: truth);

        var discBody = ParseJson(controller.Evaluate("5!", mode: "disc", steps: true));
        var ntBody = ParseJson(controller.Evaluate("gcd(12,8)", mode: "numtheory", steps: false));
        var logicBody = ParseJson(controller.Evaluate("T ∧ F", mode: "logic", steps: true));
        var truthBody = ParseJson(controller.Evaluate("p ∧ q", mode: "truth", steps: true));

        Assert.Equal("120", discBody.GetProperty("result").GetString());
        Assert.Equal("5! = 120", discBody.GetProperty("steps")[0].GetString());
        Assert.Equal("4", ntBody.GetProperty("result").GetString());
        Assert.Equal(0, ntBody.GetProperty("steps").GetArrayLength());
        Assert.Equal("False", logicBody.GetProperty("result").GetString());
        Assert.Equal("Rows: 1", truthBody.GetProperty("result").GetString());
        Assert.Equal(1, truthBody.GetProperty("table").GetProperty("rows").GetArrayLength());

        disc.VerifyAll();
        nt.VerifyAll();
        logic.VerifyAll();
        truth.VerifyAll();
    }

    [Fact]
    public void Steps_requested_for_unsupported_mode_returns_not_supported_message()
    {
        var calc = new Mock<ICalculator>(MockBehavior.Strict);
        calc.Setup(c => c.Evaluate("2+3", AngleMode.Degrees)).Returns("5");
        var controller = NewController(calculator: calc);

        var body = ParseJson(controller.Evaluate("2+3", mode: "sci", steps: true));

        Assert.Equal("5", body.GetProperty("result").GetString());
        Assert.Contains("not supported", body.GetProperty("steps")[0].GetString(), StringComparison.OrdinalIgnoreCase);
        calc.VerifyAll();
    }

    [Fact]
    public void Unimplemented_mode_returns_not_supported()
    {
        var controller = NewController();

        var body = ParseJson(controller.Evaluate("2+3", mode: "stats"));

        Assert.Equal("Not supported yet", body.GetProperty("result").GetString());
        Assert.Contains("not implemented", body.GetProperty("error").GetString());
    }

    [Fact]
    public void Expected_exception_returns_its_message()
    {
        var disc = new Mock<IDiscreteCalculator>(MockBehavior.Strict);
        disc.Setup(d => d.EvaluateWithSteps("bad")).Throws(new DiscreteMathException("Negative factorial is undefined."));
        var controller = NewController(discrete: disc);

        var body = ParseJson(controller.Evaluate("bad", mode: "disc"));

        Assert.Equal("Error", body.GetProperty("result").GetString());
        Assert.Equal("Negative factorial is undefined.", body.GetProperty("error").GetString());
        disc.VerifyAll();
    }

    [Fact]
    public void Unexpected_exception_returns_generic_message()
    {
        var calc = new Mock<ICalculator>(MockBehavior.Strict);
        calc.Setup(c => c.Evaluate("2+3", AngleMode.Degrees)).Throws(new InvalidOperationException("internal secret"));
        var controller = NewController(calculator: calc);

        var body = ParseJson(controller.Evaluate("2+3", mode: "sci"));

        Assert.Equal("Error", body.GetProperty("result").GetString());
        Assert.Equal("Something went wrong.", body.GetProperty("error").GetString());
        calc.VerifyAll();
    }

    [Fact]
    public void Circuit_mode_delegates_to_circuit_service()
    {
        var circuit = new Mock<ILogicCircuitService>(MockBehavior.Strict);
        var graph = new CircuitGraph(
            [new CircuitNode("in_A", "INPUT", "A", 0), new CircuitNode("out_Y", "OUTPUT", "Y", 1)],
            [new CircuitEdge("in_A", "out_Y", 0)],
            new Dictionary<string, int>());
        var analysis = new CircuitAnalysisResult(
            "A", "A", ["A"],
            new TruthTable(["A", "Y"], [["0", "0"], ["1", "1"]]),
            graph, graph, ["Variables: A → 2 rows"]);
        circuit.Setup(c => c.Analyze("A")).Returns(analysis);
        var controller = NewController(circuit: circuit);

        var body = ParseJson(controller.Evaluate("A", mode: "circuit", steps: true));

        Assert.Equal("A", body.GetProperty("result").GetString());
        Assert.Equal("A", body.GetProperty("circuit").GetProperty("simplifiedExpression").GetString());
        Assert.Equal(2, body.GetProperty("table").GetProperty("rows").GetArrayLength());
        circuit.VerifyAll();
    }

    [Fact]
    public void Sets_mode_forwards_client_vars_dictionary()
    {
        var sets = new Mock<ISetCalculator>(MockBehavior.Strict);
        sets.Setup(s => s.Evaluate("A∪B", It.Is<IReadOnlyDictionary<string, string?>?>(d =>
            d != null && d["A"] == "{1,2}" && d["B"] == "{3}")))
            .Returns("{1,2,3}");
        var controller = NewController(sets: sets);

        var body = ParseJson(controller.Evaluate("A∪B", mode: "sets", vars: "{\"A\":\"{1,2}\",\"B\":\"{3}\"}"));

        Assert.Equal("{1,2,3}", body.GetProperty("result").GetString());
        sets.VerifyAll();
    }
}
