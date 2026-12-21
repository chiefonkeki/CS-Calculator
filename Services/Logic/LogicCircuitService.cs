using System.Globalization;

namespace CSculator.Services.Logic;

public sealed record CircuitNode(string Id, string Kind, string Label, int Layer);

public sealed record CircuitEdge(string From, string To, int TargetPin);

public sealed record CircuitGraph(
    IReadOnlyList<CircuitNode> Nodes,
    IReadOnlyList<CircuitEdge> Edges,
    IReadOnlyDictionary<string, int> GateCounts);

public sealed record CircuitAnalysisResult(
    string Expression,
    string SimplifiedExpression,
    IReadOnlyList<string> Variables,
    TruthTable Table,
    CircuitGraph AsTypedCircuit,
    CircuitGraph SimplifiedCircuit,
    IReadOnlyList<string> Steps);

public interface ILogicCircuitService
{
    CircuitAnalysisResult Analyze(string expression);
}

public sealed class LogicCircuitService : ILogicCircuitService
{
    private const int MaxVariables = 6;

    public CircuitAnalysisResult Analyze(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new FormatException("Please enter a boolean expression.");
        }

        if (expression.Length > LogicCalculator.MaxLength)
        {
            throw new FormatException($"Expression is too long (max {LogicCalculator.MaxLength} characters).");
        }

        var trimmed = expression.Trim();
        BoolNode ast;
        IReadOnlyList<string> variables;

        if (TryParseMinterms(trimmed, out var minterms, out var mintermVars))
        {
            variables = mintermVars;
            ast = BuildSopAst(minterms, variables);
        }
        else
        {
            ast = new BoolAstParser(trimmed).Parse();
            variables = CollectVariables(ast);
        }

        if (variables.Count > MaxVariables)
        {
            throw new FormatException($"Circuit generator supports at most {MaxVariables} variables.");
        }

        var (table, mintermIndices) = EvaluateTruthTable(ast, variables);
        var simplifiedExpr = SimplifyQuineMcCluskey(mintermIndices, variables);
        var simplifiedAst = new BoolAstParser(simplifiedExpr).Parse();

        var asTypedCircuit = BuildCircuitGraph(ast);
        var simplifiedCircuit = BuildCircuitGraph(simplifiedAst);

        var steps = new List<string>
        {
            variables.Count == 0
                ? "Constant expression → 1 row"
                : $"Variables: {string.Join(", ", variables)} → {table.Rows.Count} rows",
            $"Minterms: m({string.Join(", ", mintermIndices)})",
            $"Simplified: {simplifiedExpr}"
        };

        return new CircuitAnalysisResult(
            Expression: FormatAst(ast),
            SimplifiedExpression: simplifiedExpr,
            Variables: variables,
            Table: table,
            AsTypedCircuit: asTypedCircuit,
            SimplifiedCircuit: simplifiedCircuit,
            Steps: steps);
    }

    private static bool TryParseMinterms(
        string input,
        out List<int> minterms,
        out IReadOnlyList<string> variables)
    {
        minterms = [];
        variables = [];

        if (!input.StartsWith("m(", StringComparison.OrdinalIgnoreCase) || !input.EndsWith(')'))
        {
            return false;
        }

        var inner = input[2..^1].Trim();
        if (inner.Length == 0)
        {
            variables = ["A"];
            return true;
        }

        var parts = inner.Split(',', StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var m) || m < 0)
            {
                throw new FormatException($"Invalid minterm '{part}'.");
            }
            if (!minterms.Contains(m))
            {
                minterms.Add(m);
            }
        }

        minterms.Sort();
        var max = minterms.Count == 0 ? 0 : minterms[^1];
        if (max >= (1 << MaxVariables))
        {
            throw new FormatException($"Minterm {max} exceeds {MaxVariables}-variable limit (max 63).");
        }

        var varCount = 1;
        while ((1 << varCount) <= max)
        {
            varCount++;
        }

        variables = Enumerable.Range(0, varCount)
            .Select(i => ((char)('A' + i)).ToString())
            .ToList();
        return true;
    }

    private static BoolNode BuildSopAst(IReadOnlyList<int> minterms, IReadOnlyList<string> variables)
    {
        if (minterms.Count == 0)
        {
            return new ConstNode(false);
        }

        var terms = new List<BoolNode>();
        foreach (var m in minterms)
        {
            var literals = new List<BoolNode>();
            for (var i = 0; i < variables.Count; i++)
            {
                var bit = (m >> (variables.Count - 1 - i)) & 1;
                BoolNode v = new VarNode(variables[i]);
                literals.Add(bit == 1 ? v : new NotNode(v));
            }
            terms.Add(literals.Aggregate((a, b) => new BinaryNode("AND", a, b)));
        }

        return terms.Aggregate((a, b) => new BinaryNode("OR", a, b));
    }

    private static IReadOnlyList<string> CollectVariables(BoolNode node)
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        Walk(node, set);
        return set.ToList();

        static void Walk(BoolNode n, SortedSet<string> vars)
        {
            switch (n)
            {
                case VarNode v:
                    vars.Add(v.Name);
                    break;
                case NotNode not:
                    Walk(not.Operand, vars);
                    break;
                case BinaryNode bin:
                    Walk(bin.Left, vars);
                    Walk(bin.Right, vars);
                    break;
            }
        }
    }

    private static (TruthTable Table, List<int> Minterms) EvaluateTruthTable(
        BoolNode ast,
        IReadOnlyList<string> variables)
    {
        var rows = new List<IReadOnlyList<string>>();
        var minterms = new List<int>();
        var total = 1 << variables.Count;

        for (var row = 0; row < total; row++)
        {
            var env = new Dictionary<string, bool>(variables.Count);
            var rowCells = new List<string>(variables.Count + 1);

            for (var i = 0; i < variables.Count; i++)
            {
                var bit = (row & (1 << (variables.Count - 1 - i))) != 0;
                env[variables[i]] = bit;
                rowCells.Add(bit ? "1" : "0");
            }

            var output = EvalAst(ast, env);
            if (output)
            {
                minterms.Add(row);
            }

            rowCells.Add(output ? "1" : "0");
            rows.Add(rowCells);
        }

        return (new TruthTable([.. variables, "Y"], rows), minterms);
    }

    private static bool EvalAst(BoolNode node, IReadOnlyDictionary<string, bool> env) => node switch
    {
        ConstNode c => c.Value,
        VarNode v => env[v.Name],
        NotNode n => !EvalAst(n.Operand, env),
        BinaryNode b => b.Op switch
        {
            "AND" => EvalAst(b.Left, env) & EvalAst(b.Right, env),
            "NAND" => !(EvalAst(b.Left, env) & EvalAst(b.Right, env)),
            "OR" => EvalAst(b.Left, env) | EvalAst(b.Right, env),
            "NOR" => !(EvalAst(b.Left, env) | EvalAst(b.Right, env)),
            "XOR" => EvalAst(b.Left, env) ^ EvalAst(b.Right, env),
            "XNOR" => !(EvalAst(b.Left, env) ^ EvalAst(b.Right, env)),
            _ => throw new FormatException($"Unsupported gate '{b.Op}'.")
        },
        _ => throw new FormatException("Invalid AST node.")
    };

    private static string SimplifyQuineMcCluskey(List<int> minterms, IReadOnlyList<string> variables)
    {
        if (minterms.Count == 0)
        {
            return "0";
        }

        if (variables.Count == 0 || minterms.Count == (1 << variables.Count))
        {
            return "1";
        }

        var current = minterms.Select(m => new Implicant(m, 0, [m])).ToList();
        var primes = new List<Implicant>();

        while (current.Count > 0)
        {
            var used = new HashSet<int>();
            var nextMap = new Dictionary<(int Bits, int Mask), Implicant>();

            for (var i = 0; i < current.Count; i++)
            {
                for (var j = i + 1; j < current.Count; j++)
                {
                    var a = current[i];
                    var b = current[j];
                    if (a.Mask != b.Mask) continue;

                    var diff = a.Bits ^ b.Bits;
                    if (diff != 0 && (diff & (diff - 1)) == 0)
                    {
                        used.Add(i);
                        used.Add(j);
                        var newMask = a.Mask | diff;
                        var newBits = a.Bits & ~newMask;
                        var key = (newBits, newMask);
                        if (!nextMap.ContainsKey(key))
                        {
                            nextMap[key] = new Implicant(
                                newBits,
                                newMask,
                                a.Minterms.Concat(b.Minterms).Distinct().ToList());
                        }
                    }
                }
            }

            for (var i = 0; i < current.Count; i++)
            {
                if (!used.Contains(i))
                {
                    primes.Add(current[i]);
                }
            }

            current = nextMap.Values.ToList();
        }

        // Select essential prime implicants, then greedily cover remaining minterms.
        var uncovered = new HashSet<int>(minterms);
        var selected = new List<Implicant>();

        foreach (var m in minterms)
        {
            var covering = primes.Where(p => p.Minterms.Contains(m)).ToList();
            if (covering.Count == 1 && !selected.Contains(covering[0]))
            {
                selected.Add(covering[0]);
                foreach (var covered in covering[0].Minterms)
                {
                    uncovered.Remove(covered);
                }
            }
        }

        while (uncovered.Count > 0)
        {
            var best = primes
                .Where(p => !selected.Contains(p))
                .OrderByDescending(p => p.Minterms.Count(uncovered.Contains))
                .ThenBy(p => CountLiterals(p, variables.Count))
                .First();

            selected.Add(best);
            foreach (var covered in best.Minterms)
            {
                uncovered.Remove(covered);
            }
        }

        return string.Join(" + ", selected.Select(p => FormatImplicant(p, variables)));
    }

    private static int CountLiterals(Implicant imp, int varCount)
    {
        var count = 0;
        for (var i = 0; i < varCount; i++)
        {
            if ((imp.Mask & (1 << i)) == 0) count++;
        }
        return count;
    }

    private static string FormatImplicant(Implicant imp, IReadOnlyList<string> variables)
    {
        var parts = new List<string>();
        for (var i = 0; i < variables.Count; i++)
        {
            var bitPos = variables.Count - 1 - i;
            if ((imp.Mask & (1 << bitPos)) != 0)
            {
                continue;
            }

            var isOne = (imp.Bits & (1 << bitPos)) != 0;
            parts.Add(isOne ? variables[i] : $"{variables[i]}'");
        }

        return parts.Count == 0 ? "1" : string.Join("·", parts);
    }

    private static CircuitGraph BuildCircuitGraph(BoolNode ast)
    {
        var nodes = new List<CircuitNode>();
        var edges = new List<CircuitEdge>();
        var gateCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var inputNodes = new Dictionary<string, CircuitNode>(StringComparer.Ordinal);
        var gateCounter = 0;

        CircuitNode BuildNode(BoolNode node)
        {
            switch (node)
            {
                case VarNode v:
                    if (!inputNodes.TryGetValue(v.Name, out var existing))
                    {
                        existing = new CircuitNode($"in_{v.Name}", "INPUT", v.Name, 0);
                        inputNodes[v.Name] = existing;
                        nodes.Add(existing);
                    }
                    return existing;

                case ConstNode c:
                    var constId = $"const_{++gateCounter}";
                    var constNode = new CircuitNode(constId, "CONST", c.Value ? "1" : "0", 0);
                    nodes.Add(constNode);
                    return constNode;

                case NotNode n:
                    var child = BuildNode(n.Operand);
                    var notId = $"g{++gateCounter}";
                    var notNode = new CircuitNode(notId, "NOT", "NOT", child.Layer + 1);
                    nodes.Add(notNode);
                    edges.Add(new CircuitEdge(child.Id, notId, 0));
                    gateCounts["NOT"] = gateCounts.GetValueOrDefault("NOT") + 1;
                    return notNode;

                case BinaryNode b:
                    var left = BuildNode(b.Left);
                    var right = BuildNode(b.Right);
                    var gateId = $"g{++gateCounter}";
                    var layer = Math.Max(left.Layer, right.Layer) + 1;
                    var gateNode = new CircuitNode(gateId, b.Op, b.Op, layer);
                    nodes.Add(gateNode);
                    edges.Add(new CircuitEdge(left.Id, gateId, 0));
                    edges.Add(new CircuitEdge(right.Id, gateId, 1));
                    gateCounts[b.Op] = gateCounts.GetValueOrDefault(b.Op) + 1;
                    return gateNode;

                default:
                    throw new FormatException("Unsupported AST node.");
            }
        }

        var root = BuildNode(ast);
        var outputNode = new CircuitNode("out_Y", "OUTPUT", "Y", root.Layer + 1);
        nodes.Add(outputNode);
        edges.Add(new CircuitEdge(root.Id, outputNode.Id, 0));

        return new CircuitGraph(nodes, edges, gateCounts);
    }

    private static string FormatAst(BoolNode node) => node switch
    {
        ConstNode c => c.Value ? "1" : "0",
        VarNode v => v.Name,
        NotNode n => n.Operand is VarNode ? $"{FormatAst(n.Operand)}'" : $"NOT ({FormatAst(n.Operand)})",
        BinaryNode b => $"({FormatAst(b.Left)} {b.Op} {FormatAst(b.Right)})",
        _ => ""
    };

    private sealed record Implicant(int Bits, int Mask, List<int> Minterms);

    private abstract record BoolNode;
    private sealed record ConstNode(bool Value) : BoolNode;
    private sealed record VarNode(string Name) : BoolNode;
    private sealed record NotNode(BoolNode Operand) : BoolNode;
    private sealed record BinaryNode(string Op, BoolNode Left, BoolNode Right) : BoolNode;

    private sealed class BoolAstParser
    {
        private readonly List<string> _tokens;
        private int _pos;

        public BoolAstParser(string input)
        {
            _tokens = Tokenize(input);
        }

        private string Current => _pos < _tokens.Count ? _tokens[_pos] : "";

        public BoolNode Parse()
        {
            var node = ParseOr();
            if (_pos < _tokens.Count)
            {
                throw new FormatException($"Unexpected token '{Current}'.");
            }
            return node;
        }

        private BoolNode ParseOr()
        {
            var left = ParseXor();
            while (true)
            {
                if (TryConsume("OR"))
                {
                    left = new BinaryNode("OR", left, ParseXor());
                }
                else if (TryConsume("NOR"))
                {
                    left = new BinaryNode("NOR", left, ParseXor());
                }
                else
                {
                    return left;
                }
            }
        }

        private BoolNode ParseXor()
        {
            var left = ParseAnd();
            while (true)
            {
                if (TryConsume("XOR"))
                {
                    left = new BinaryNode("XOR", left, ParseAnd());
                }
                else if (TryConsume("XNOR"))
                {
                    left = new BinaryNode("XNOR", left, ParseAnd());
                }
                else
                {
                    return left;
                }
            }
        }

        private BoolNode ParseAnd()
        {
            var left = ParseNot();
            while (true)
            {
                if (TryConsume("AND"))
                {
                    left = new BinaryNode("AND", left, ParseNot());
                }
                else if (TryConsume("NAND"))
                {
                    left = new BinaryNode("NAND", left, ParseNot());
                }
                else
                {
                    return left;
                }
            }
        }

        private BoolNode ParseNot()
        {
            if (TryConsume("NOT"))
            {
                return new NotNode(ParseNot());
            }

            var node = ParsePrimary();
            while (TryConsume("'"))
            {
                node = new NotNode(node);
            }
            return node;
        }

        private BoolNode ParsePrimary()
        {
            if (TryConsume("0")) return new ConstNode(false);
            if (TryConsume("1")) return new ConstNode(true);
            if (TryConsume("("))
            {
                var inner = ParseOr();
                if (!TryConsume(")"))
                {
                    throw new FormatException("Missing ')'.");
                }
                return inner;
            }

            if (Current.Length == 1 && char.IsAsciiLetter(Current[0]))
            {
                var name = Current;
                _pos++;
                return new VarNode(name);
            }

            throw new FormatException(string.IsNullOrEmpty(Current)
                ? "Unexpected end of expression."
                : $"Unexpected token '{Current}'.");
        }

        private bool TryConsume(string token)
        {
            if (Current != token) return false;
            _pos++;
            return true;
        }

        private static List<string> Tokenize(string input)
        {
            var tokens = new List<string>();
            var i = 0;

            while (i < input.Length)
            {
                var c = input[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (char.IsAsciiLetter(c))
                {
                    var start = i;
                    while (i < input.Length && char.IsAsciiLetter(input[i])) i++;
                    var word = input[start..i].ToUpperInvariant();
                    switch (word)
                    {
                        case "AND" or "NAND" or "OR" or "NOR" or "XOR" or "XNOR" or "NOT":
                            tokens.Add(word);
                            break;
                        case "TRU":
                            tokens.Add("1");
                            break;
                        case "FAL":
                            tokens.Add("0");
                            break;
                        default:
                            if (word.Length == 1)
                            {
                                tokens.Add(word);
                            }
                            else
                            {
                                throw new FormatException($"Variables must be single letters; '{word}' is not a valid operator or variable.");
                            }
                            break;
                    }
                    continue;
                }

                if (c is '0' or '1')
                {
                    tokens.Add(c.ToString());
                    i++;
                    continue;
                }

                var mapped = c switch
                {
                    '(' => "(",
                    ')' => ")",
                    '\'' or '′' => "'",
                    '¬' or '~' or '!' => "NOT",
                    '∧' or '*' or '×' or '·' or '⋅' or '&' => "AND",
                    '∨' or '+' or '|' => "OR",
                    '⊕' => "XOR",
                    '⊙' => "XNOR",
                    '↑' => "NAND",
                    '↓' => "NOR",
                    _ => throw new FormatException($"Unexpected character '{c}'.")
                };
                tokens.Add(mapped);
                i++;
            }

            return tokens;
        }
    }
}
