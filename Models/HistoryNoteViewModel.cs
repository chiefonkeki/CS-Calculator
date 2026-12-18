using System.ComponentModel.DataAnnotations;

namespace CSculator.Models;

/// <summary>Only the note can be edited, so nothing else can be changed through the form.</summary>
public class HistoryNoteViewModel
{
    public int Id { get; set; }

    // Shown for context only. Nullable so the form does not have to post it back.
    public string? Expression { get; set; }

    [StringLength(200)]
    public string? Note { get; set; }
}