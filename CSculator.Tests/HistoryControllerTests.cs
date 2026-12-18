using System.Text.Json;
using CSculator.Controllers;
using CSculator.Data;
using CSculator.Models;
using CSculator.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CSculator.Tests;

public sealed class HistoryControllerTests : IDisposable
{
    private static readonly DateTime Start = new(2026, 12, 18, 8, 0, 0, DateTimeKind.Utc);

    // A real (in-memory) SQLite database, so ExecuteDelete and constraints behave like a real one.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;

    public HistoryControllerTests()
    {
        _connection.Open();

        _db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class FixedClientId(string id) : IClientIdProvider
    {
        public string GetOrCreate() => id;
    }

    private HistoryController ControllerFor(string clientId) => new(_db, new FixedClientId(clientId));

    private CalculationHistory Seed(string clientId, string expression, int minutes = 0, string result = "1")
    {
        var entry = new CalculationHistory
        {
            ClientId = clientId,
            Mode = "sci",
            Expression = expression,
            Result = result,
            CreatedAt = Start.AddMinutes(minutes)
        };

        _db.CalculationHistory.Add(entry);
        _db.SaveChanges();
        return entry;
    }

    private List<CalculationHistory> Saved() => _db.CalculationHistory.AsNoTracking().ToList();

    [Fact]
    public async Task Index_ShowsOnlyOwnEntriesNewestFirst()
    {
        Seed("a", "old", minutes: 0);
        Seed("a", "new", minutes: 5);
        Seed("b", "other", minutes: 9);

        var view = Assert.IsType<ViewResult>(await ControllerFor("a").Index());
        var items = Assert.IsAssignableFrom<IEnumerable<CalculationHistory>>(view.Model);

        Assert.Equal(new[] { "new", "old" }, items.Select(i => i.Expression));
    }

    [Fact]
    public async Task Create_SavesEntryForThisClient()
    {
        var input = new CalculationHistoryInput { Mode = "sci", Expression = "2+3", Result = "5" };

        Assert.IsType<NoContentResult>(await ControllerFor("a").Create(input));

        var saved = Assert.Single(Saved());
        Assert.Equal("a", saved.ClientId);
        Assert.Equal("2+3", saved.Expression);
        Assert.Equal("5", saved.Result);
    }

    [Fact]
    public async Task Create_RejectsInvalidInput()
    {
        var controller = ControllerFor("a");
        controller.ModelState.AddModelError("Mode", "Required");

        Assert.IsType<BadRequestResult>(await controller.Create(new CalculationHistoryInput()));
        Assert.Empty(Saved());
    }

    [Theory]
    [InlineData("  my note  ", "my note")]
    [InlineData("   ", null)]
    public async Task Edit_SavesTrimmedNoteOrClearsIt(string note, string? expected)
    {
        var entry = Seed("a", "2+3");

        var result = await ControllerFor("a").Edit(new HistoryNoteViewModel { Id = entry.Id, Note = note });

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(expected, Assert.Single(Saved()).Note);
    }

    [Fact]
    public async Task Edit_CannotChangeAnotherClientsEntry()
    {
        var entry = Seed("a", "2+3");

        var result = await ControllerFor("b").Edit(new HistoryNoteViewModel { Id = entry.Id, Note = "x" });

        Assert.IsType<NotFoundResult>(result);
        Assert.Null(Assert.Single(Saved()).Note);
    }

    [Fact]
    public async Task Edit_WithInvalidModel_ShowsFormAgain()
    {
        var entry = Seed("a", "2+3");
        var controller = ControllerFor("a");
        controller.ModelState.AddModelError("Note", "Too long");

        var view = Assert.IsType<ViewResult>(
            await controller.Edit(new HistoryNoteViewModel { Id = entry.Id, Note = "x" }));

        Assert.Equal("2+3", Assert.IsType<HistoryNoteViewModel>(view.Model).Expression);
        Assert.Null(Assert.Single(Saved()).Note);
    }

    [Fact]
    public async Task Delete_RemovesOwnEntry()
    {
        var entry = Seed("a", "2+3");

        Assert.IsType<RedirectToActionResult>(await ControllerFor("a").Delete(entry.Id));
        Assert.Empty(Saved());
    }

    [Fact]
    public async Task Delete_LeavesAnotherClientsEntry()
    {
        var entry = Seed("a", "2+3");

        await ControllerFor("b").Delete(entry.Id);

        Assert.Single(Saved());
    }

    [Fact]
    public async Task ClearAll_RemovesOnlyOwnEntries()
    {
        Seed("a", "one");
        Seed("a", "two");
        Seed("b", "keep");

        await ControllerFor("a").ClearAll();

        Assert.Equal("keep", Assert.Single(Saved()).Expression);
    }

    [Fact]
    public async Task Recent_GivesLatest50_AndShortensLongResults()
    {
        for (var i = 0; i < 60; i++)
        {
            Seed("a", $"e{i}", minutes: i, result: i == 59 ? new string('x', 300) : "1");
        }

        var json = Assert.IsType<JsonResult>(await ControllerFor("a").Recent());
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(json.Value));
        var items = doc.RootElement;

        Assert.Equal(50, items.GetArrayLength());
        Assert.Equal("e59", items[0].GetProperty("e").GetString());
        Assert.Equal(200, items[0].GetProperty("r").GetString()!.Length);
    }
}