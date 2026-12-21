using CSculator.Services.Logic;
using Xunit;

namespace CSculator.Tests;

public class LogicCircuitServiceTests
{
    private readonly ILogicCircuitService _service = new LogicCircuitService();

    [Fact]
    public void Word_and_symbol_operators_build_truth_table_and_circuit()
    {
        var result = _service.Analyze("A AND (B OR NOT C)");

        Assert.Equal(["A", "B", "C"], result.Variables);
        Assert.Equal(8, result.Table.Rows.Count);
        Assert.NotEmpty(result.AsTypedCircuit.Nodes);
        Assert.NotEmpty(result.AsTypedCircuit.Edges);
        Assert.True(result.AsTypedCircuit.GateCounts.ContainsKey("AND"));
        Assert.True(result.AsTypedCircuit.GateCounts.ContainsKey("OR"));
        Assert.True(result.AsTypedCircuit.GateCounts.ContainsKey("NOT"));
        Assert.Contains(result.AsTypedCircuit.Nodes, n => n.Kind == "OUTPUT" && n.Label == "Y");
    }

    [Fact]
    public void Algebraic_notation_simplifies_via_quine_mccluskey()
    {
        var result = _service.Analyze("A·B + A·B'");

        Assert.Equal("A", result.SimplifiedExpression);
        Assert.Equal(["A", "B"], result.Variables);
        Assert.Empty(result.SimplifiedCircuit.GateCounts);
    }

    [Fact]
    public void Minterms_input_derives_variables_truth_table_and_simplified_sop()
    {
        var result = _service.Analyze("m(1,3,5,7)");

        Assert.Equal(["A", "B", "C"], result.Variables);
        Assert.Equal("C", result.SimplifiedExpression);
        Assert.Equal(8, result.Table.Rows.Count);
    }

    [Fact]
    public void More_than_6_variables_throws_clear_error()
    {
        var ex = Assert.Throws<FormatException>(() => _service.Analyze("A+B+C+D+E+F+G"));

        Assert.Contains("6 variables", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A AND")]
    [InlineData("A $ B")]
    public void Invalid_circuit_expression_throws_format_exception(string expr)
    {
        Assert.Throws<FormatException>(() => _service.Analyze(expr));
    }
}
