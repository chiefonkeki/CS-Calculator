using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

public sealed class SetCalculator(SetMemory memory) : ISetCalculator
{
    private readonly SetTokenizer _tokenizer = new();

    public string Evaluate(string expression) => Evaluate(expression, vars: null);

    public string Evaluate(string expression, IReadOnlyDictionary<string, string?>? vars)
    {
        try
        {
            var requestMemory = new SetMemory();
            if (vars is not null)
            {
                foreach (var (name, raw) in vars)
                {
                    if (string.IsNullOrWhiteSpace(raw))
                    {
                        continue;
                    }

                    var varTokens = _tokenizer.Tokenize(raw);
                    var parsed = ParseValueOnly(varTokens, requestMemory);
                    requestMemory.Store(name, parsed);
                }
            }
            else
            {
                // Preserve existing single-process SetMemory behavior when no client vars map is passed.
                requestMemory = memory;
            }

            var tokens = _tokenizer.Tokenize(expression);
            return new SetParser(
                tokens,
                requestMemory,
                universeProvider: () => InferUniverse(tokens, requestMemory, vars)).Parse();
        }
        catch (FormatException ex)
        {
            return ex.Message;
        }
    }

    private static SetValue ParseValueOnly(IReadOnlyList<Token> tokens, SetMemory mem)
    {
        var tempMem = new SetMemory();
        var formatted = new SetParser(tokens, mem).Parse();
        if (formatted == "True" || formatted == "False")
        {
            throw new FormatException("Set variable cannot hold a boolean.");
        }

        var reTokens = new SetTokenizer().Tokenize(formatted);
        // Evaluate literal into SetValue via assignment to a scratch key.
        var scratch = new List<Token>
        {
            new(TokenKind.Name, "__tmp"),
            new(TokenKind.Operator, "=")
        };
        scratch.AddRange(reTokens);
        new SetParser(scratch, tempMem).Parse();
        tempMem.TryGet("__tmp", out var val);
        return val ?? SetValue.Empty;
    }

    private static SetValue InferUniverse(
        IReadOnlyList<Token> exprTokens,
        SetMemory mem,
        IReadOnlyDictionary<string, string?>? vars)
    {
        var elements = new List<SetElement>();

        if (vars is not null)
        {
            foreach (var name in new[] { "A", "B", "C" })
            {
                if (mem.TryGet(name, out var stored))
                {
                    elements.AddRange(stored.Elements);
                }
            }
        }

        // Collect all literal elements appearing inside the expression itself.
        for (var i = 0; i < exprTokens.Count; i++)
        {
            if (exprTokens[i].Kind == TokenKind.Number)
            {
                var negative = i > 0 && exprTokens[i - 1].Kind == TokenKind.Operator && exprTokens[i - 1].Text == "-";
                elements.Add(new NumberElement(negative ? -exprTokens[i].Value : exprTokens[i].Value));
            }
        }

        return new SetValue(elements);
    }
}
