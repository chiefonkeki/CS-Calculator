using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CSculator.Models;

[Index(nameof(ClientId))]
public class CalculationHistory
{
    public int Id { get; set; }

    [Required, StringLength(64)]
    public string ClientId { get; set; } = "";

    [Required, StringLength(20)]
    public string Mode { get; set; } = "";

    [Required, StringLength(500)]
    public string Expression { get; set; } = "";

    [Required] // no length limit: 1000! has over 2,500 digits
    public string Result { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(200)]
    public string? Note { get; set; }
}