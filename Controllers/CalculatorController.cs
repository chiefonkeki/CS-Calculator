using CSculator.Services;
using CSculator.Services.Sets;
using CSculator.Services.NumTheory;
using Microsoft.AspNetCore.Mvc;
using CSculator.Services.Discrete;
using CSculator.Services.Logic;

namespace CSculator.Controllers;

public class CalculatorController(
    ICalculator calculator,
    ISetCalculator setCalculator,
    IDiscreteCalculator discreteCalculator,
    INumTheoryCalculator numTheoryCalculator,
    ILogicCalculator logicCalculator) : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Evaluate(
        string? expression,
        string mode = "sci",
        string angle = "deg",
        string numberBase = "dec",
        bool steps = false)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return Reply(result: "0", error: "Please enter an expression.");
        }

        try
        {
            return mode switch
            {
                "bin" or "oct" or "hex" => EvaluateProgrammer(expression, numberBase),
                "sci" => Reply(calculator.Evaluate(expression)),
                "sets" => Reply(setCalculator.Evaluate(expression)),
                "disc" => Reply(discreteCalculator.Evaluate(expression)),
                "numtheory" => Reply(numTheoryCalculator.Evaluate(expression)),
                "logic" => Reply(logicCalculator.Evaluate(expression)),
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

    private IActionResult EvaluateProgrammer(string expression, string numberBase)
    {
        var prog = ProgrammerMode.Evaluate(expression, numberBase);
        return Reply(prog.Result, bases: prog.Bases);
    }

    // Builds the JSON shape the front end expects. Steps are not produced by
    // the current engine, so the list is always empty.
    private JsonResult Reply(string result, object? bases = null, string? error = null) =>
        Json(new
        {
            result,
            bases,
            table = (object?)null,
            steps = Array.Empty<string>(),
            error
        });
}