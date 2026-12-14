
using Microsoft.AspNetCore.Mvc;
using CSculator.Services;

namespace CSculator.Controllers;

public class CalculatorController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Evaluate(
        string? expression,
        string mode = "sci",
        string angle = "deg",
        string numberBase = "dec",
        bool steps = false)
    {
        expression ??= "";

        if (string.IsNullOrWhiteSpace(expression))
        {
            return Json(new
            {
                result = "0",
                bases = (object?)null,
                table = (object?)null,
                steps = new List<string>(),
                error = "Please enter an expression."
            });
        }

        try
        {
            // Binary, Octal, and Hexadecimal modes
            if (mode == "bin" || mode == "oct" || mode == "hex")
            {
                var prog = ProgrammerMode.Evaluate(
                    expression,
                    numberBase
                );

                return Json(new
                {
                    result = prog.Result,
                    bases = prog.Bases,
                    table = (object?)null,
                    steps = new List<string>(),
                    error = (string?)null
                });
            }

            // Scientific mode
            if (mode == "sci")
            {
                string result = CalculatorEngine.Evaluate(
                    expression,
                    mode,
                    angle,
                    numberBase
                );

                return Json(new
                {
                    result,
                    bases = (object?)null,
                    table = (object?)null,
                    steps = new List<string>(),
                    error = (string?)null
                });
            }

            return Json(new
            {
                result = "Not supported yet",
                bases = (object?)null,
                table = (object?)null,
                steps = new List<string>(),
                error = $"The {mode} calculator mode is not implemented yet."
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                result = "Error",
                bases = (object?)null,
                table = (object?)null,
                steps = new List<string>(),
                error = ex.Message
            });
        }
    }
}
