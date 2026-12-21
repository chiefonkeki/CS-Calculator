namespace CSculator.Services.Sets;

public interface ISetCalculator
{
    string Evaluate(string expression);

    string Evaluate(string expression, IReadOnlyDictionary<string, string?>? vars);
}
