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
    ITruthTableCalculator truthTable) : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Evaluate(
        string? expression,
        string mode = "sci",
        string angle = "deg",
        bool steps = false)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return Reply(result: "0", error: "Please enter an expression.");
        }

        var angleMode = angle == "rad" ? AngleMode.Radians : AngleMode.Degrees;

        try
        {
            return mode switch
            {
                "sci" => Reply(calculator.Evaluate(expression, angleMode)),
                "sets" => Reply(setCalculator.Evaluate(expression)),
                "dec" or "bin" or "oct" or "hex" => EvaluateProgrammer(expression, mode),
                "disc" => EvaluateDiscrete(expression),
                "numtheory" => EvaluateNumTheory(expression),
                "logic" => EvaluateLogic(expression),
                "truth" => EvaluateTruthTable(expression),
                _ => Reply(
                    result: "Not supported yet",
                    error: $"The {mode} calculator mode is not implemented yet.")
            };
        }
        catch (Exception ex)
        {
            return Reply(result: "Error", error: ex.Message);
        }
    }

    private IActionResult EvaluateProgrammer(string expression, string mode)
    {
       var prog = programmer.Evaluate(expression, mode);
        return Reply(prog.Result, bases: prog.Bases, steps: prog.Steps);
    }

    private IActionResult EvaluateTruthTable(string expression)
    {
        var outcome = truthTable.Build(expression);

        return outcome.Table is null
            ? Reply("Error", error: outcome.Error)
            : Reply($"Rows: {outcome.Table.Rows.Count}", table: outcome.Table, steps: outcome.Steps);
    }

    private IActionResult EvaluateLogic(string expression)
    {
        var outcome = logic.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: outcome.Steps);
    }

    private IActionResult EvaluateDiscrete(string expression)
    {
        var outcome = discrete.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: outcome.Steps);
    }

    private IActionResult EvaluateNumTheory(string expression)
    {
        var outcome = numTheory.EvaluateWithSteps(expression);
        return Reply(outcome.Result, steps: outcome.Steps);
    }

    // Builds the JSON shape the front end expects. Steps are not implemented yet,
    // so the list is always empty.
    private JsonResult Reply(
        string result,
        object? table = null,
        object? bases = null,
        string? error = null,
        IEnumerable<string>? steps = null) =>
        Json(new
        {
            result,
            bases,
            table,
            steps = steps ?? Array.Empty<string>(),
            error
        });
}