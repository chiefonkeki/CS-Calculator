using CSculator.Data;
using CSculator.Models;
using CSculator.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CSculator.Controllers;

public class HistoryController(ApplicationDbContext db, IClientIdProvider clientIds) : Controller
{
    // Read
    public async Task<IActionResult> Index()
    {
        var clientId = clientIds.GetOrCreate();

        var items = await db.CalculationHistory
            .Where(h => h.ClientId == clientId)
            .OrderByDescending(h => h.CreatedAt)
            .ToListAsync();

        return View(items);
    }

    // Read: the calculator loads these into its HIST screen when the page opens.
    [HttpGet]
    public async Task<IActionResult> Recent()
    {
        var clientId = clientIds.GetOrCreate();

        var items = await db.CalculationHistory
            .Where(h => h.ClientId == clientId)
            .OrderByDescending(h => h.CreatedAt)
            .Take(50)
            .Select(h => new
            {
                e = h.Expression,
                r = h.Result.Length > 200 ? h.Result.Substring(0, 200) : h.Result,
                m = h.Mode
            })
            .ToListAsync();

        return Json(items);
    }

    // Create: called by calculator.js after each finished calculation.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] CalculationHistoryInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        db.CalculationHistory.Add(new CalculationHistory
        {
            ClientId = clientIds.GetOrCreate(),
            Mode = input.Mode,
            Expression = input.Expression,
            Result = input.Result
        });

        await db.SaveChangesAsync();
        return NoContent();
    }

    // Update (the note)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var entry = await Find(id);

        return entry is null
            ? NotFound()
            : View(new HistoryNoteViewModel { Id = entry.Id, Expression = entry.Expression, Note = entry.Note });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(HistoryNoteViewModel model)
    {
        var entry = await Find(model.Id);

        if (entry is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Expression = entry.Expression;
            return View(model);
        }

        entry.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Delete one entry
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var entry = await Find(id);

        if (entry is not null)
        {
            db.CalculationHistory.Remove(entry);
            await db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // Delete all of this browser's entries
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearAll()
    {
        var clientId = clientIds.GetOrCreate();

        await db.CalculationHistory
            .Where(h => h.ClientId == clientId)
            .ExecuteDeleteAsync();

        return RedirectToAction(nameof(Index));
    }

    // Only finds entries that belong to this browser, so nobody can edit another person's.
    private Task<CalculationHistory?> Find(int id)
    {
        var clientId = clientIds.GetOrCreate();

        return db.CalculationHistory.FirstOrDefaultAsync(h => h.Id == id && h.ClientId == clientId);
    }
}