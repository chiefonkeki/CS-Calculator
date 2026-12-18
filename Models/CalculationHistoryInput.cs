using System.ComponentModel.DataAnnotations;

namespace CSculator.Models;

/// <summary>What the calculator page sends after each calculation.</summary>
public class CalculationHistoryInput
{
    [Required, StringLength(20)]
    public string Mode { get; set; } = "";

    [Required, StringLength(500)]
    public string Expression { get; set; } = "";

    [Required]
    public string Result { get; set; } = "";
}