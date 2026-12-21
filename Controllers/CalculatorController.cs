using System.Text.Json;
using CSculator.Models;
using CSculator.Services;
using CSculator.Services.Discrete;
using CSculator.Services.Library;
using CSculator.Services.Logic;
using CSculator.Services.NumTheory;
using CSculator.Services.Programmer;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;

namespace CSculator.Controllers;

public class CalculatorController(
    ICalculator calculator,
    ISetCalculator setCalculator,
    IProgrammerCalculator programmer,
    IDiscreteCalculator discrete,
    INumTheoryCalculator numTheory,
    ILogicCalculator logic,
    ITruthTableCalculator truthTable,
    ILogicCircuitService circuitService,
    ILogger<CalculatorController> logger) : Controller
{
    private static readonly string[] StepsNotSupported = ["Steps are not supported for this mode."];

    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Evaluate(
        string? expression,
        string mode = CalculatorModes.Scientific,
        string angle = "deg",
        bool steps = false,
        int bits = 64,
        bool signed = true,
        string? vars = null)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return Reply(result: "0", error: "Please enter an expression.");
        }

        var normalizedMode = (mode ?? string.Empty).Trim().ToLowerInvariant();
        var angleMode = string.Equals(angle, "rad", StringComparison.OrdinalIgnoreCase)
            ? AngleMode.Radians
            : AngleMode.Degrees;

        try
        {
            return normalizedMode switch
            {
                CalculatorModes.Scientific => Reply(
                    calculator.Evaluate(expression, angleMode),
                    steps: steps ? StepsNotSupported : null),
                CalculatorModes.Sets => Reply(
                    EvaluateSets(expression, vars),
                    steps: steps ? StepsNotSupported : null),
                CalculatorModes.Base
                    or CalculatorModes.Decimal
                    or CalculatorModes.Binary
                    or CalculatorModes.Octal
                    or CalculatorModes.Hexadecimal => EvaluateProgrammer(expression, normalizedMode, bits, signed, steps),
                CalculatorModes.Discrete => EvaluateDiscrete(expression, steps),
                CalculatorModes.NumberTheory => EvaluateNumTheory(expression, steps),
                CalculatorModes.Logic => EvaluateLogic(expression, steps),
                CalculatorModes.TruthTable => EvaluateTruthTable(expression, steps),
                CalculatorModes.Circuit => EvaluateCircuit(expression, steps),
                _ => Reply(
                    result: "Not supported yet",
                    error: $"The {mode} calculator mode is not implemented yet.")
            };
        }
        catch (Exception ex) when (ex is FormatException
                                       or DivideByZeroException
                                       or OverflowException
                                       or DiscreteMathException
                                       or ArgumentException)
        {
            return Reply(result: "Error", error: ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error evaluating expression in mode {Mode}.", normalizedMode);
            return Reply(result: "Error", error: "Something went wrong.");
        }
    }

    private string EvaluateSets(string expression, string? vars)
    {
        if (string.IsNullOrWhiteSpace(vars))
        {
            return setCalculator.Evaluate(expression);
        }

        Dictionary<string, string?>? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<Dictionary<string, string?>>(vars);
        }
        catch (JsonException)
        {
            throw new FormatException("Invalid set variables payload.");
        }

        return setCalculator.Evaluate(expression, parsed);
    }

    private IActionResult EvaluateProgrammer(string expression, string mode, int bits, bool signed, bool includeSteps)
    {
        var prog = programmer.Evaluate(expression, mode, bits, signed);
        var error = prog.Bases is null ? prog.Result : null;
        return Reply(
            prog.Result,
            bases: prog.Bases,
            error: error,
            steps: includeSteps ? prog.Steps : null);
    }

    private IActionResult EvaluateTruthTable(string expression, bool includeSteps)
    {
        var outcome = truthTable.Build(expression);

        return outcome.Table is null
            ? Reply("Error", error: outcome.Error)
            : Reply(
                $"Rows: {outcome.Table.Rows.Count}",
                table: outcome.Table,
                steps: includeSteps ? outcome.Steps : null);
    }

    private IActionResult EvaluateLogic(string expression, bool includeSteps)
    {
        var outcome = logic.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: includeSteps ? outcome.Steps : null);
    }

    private IActionResult EvaluateDiscrete(string expression, bool includeSteps)
    {
        var outcome = discrete.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: includeSteps ? outcome.Steps : null);
    }

    private IActionResult EvaluateNumTheory(string expression, bool includeSteps)
    {
        var outcome = numTheory.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: includeSteps ? outcome.Steps : null);
    }

    private IActionResult EvaluateCircuit(string expression, bool includeSteps)
    {
        var analysis = circuitService.Analyze(expression);
        return Reply(
            analysis.SimplifiedExpression,
            table: analysis.Table,
            steps: includeSteps ? analysis.Steps : null,
            circuit: analysis);
    }

    private JsonResult Reply(
        string result,
        object? table = null,
        object? bases = null,
        string? error = null,
        IReadOnlyList<string>? steps = null,
        object? circuit = null) =>
        Json(new EvaluateResponse(
            Result: result,
            Bases: bases,
            Table: table,
            Steps: steps ?? Array.Empty<string>(),
            Error: error,
            Circuit: circuit));
}
