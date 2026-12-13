namespace CSculator.Models;

public class CalcResult
{
    public string Value { get; set; } = "";
    public List<string> Steps { get; set; } = new();
    public bool Overflow { get; set; }
    public string? Error { get; set; }
    public bool IsValid => Error == null;
}