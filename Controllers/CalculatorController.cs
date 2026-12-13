using Microsoft.AspNetCore.Mvc;
using CSculator.Services;

namespace CSculator.Controllers;

public class CalculatorController : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Evaluate(string? expression, string mode = "sci",
        string angle = "deg", string numberBase = "dec")
    {
        if (mode == "prog")
        {
            var prog = ProgrammerMode.Evaluate(expression ?? "", numberBase);
            return Json(new { result = prog.Result, bases = prog.Bases });
        }

        string result = CalculatorEngine.Evaluate(expression ?? "", mode, angle, numberBase);
        return Json(new { result });
    }
}