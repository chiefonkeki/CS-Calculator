using CSculator.Services;
using CSculator.Services.Library;
using CSculator.Services.Sets;
using Microsoft.AspNetCore.Mvc;

namespace CSculator.Controllers;

public class CalculatorController(ICalculator calculator, ISetCalculator setCalculator) : Controller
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

    // Builds the JSON shape the front end expects. Steps are not produced yet,
    // so the list is always empty.
    private JsonResult Reply(
        string result,
        object? table = null,
        object? bases = null,
        string? error = null) =>
        Json(new
        {
            result,
            bases,
            table,
            steps = Array.Empty<string>(),
            error
        });
}