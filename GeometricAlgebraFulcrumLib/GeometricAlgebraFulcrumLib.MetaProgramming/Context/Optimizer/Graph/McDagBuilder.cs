using System.Text;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.HeadSpecs;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Variables;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

/// <summary>
/// Creates hash-consed <see cref="McDagNode"/> objects and applies local,
/// semantics-preserving rewrite rules while doing so.
/// </summary>
/// <remarks>
/// <para>Rewrite rules (applied bottom-up, at node creation):</para>
/// <list type="bullet">
/// <item>Constant folding of arithmetic on literal numbers (only when
/// <see cref="MetaContextOptions.PropagateConstants"/> is true). Folding is done in
/// IEEE double arithmetic, exactly like the generated code would do at run time.</item>
/// <item>Algebraic identities: x + 0, x * 1, x * 0, x - 0, 0 - x, x - x, x / 1,
/// x ^ 1, x ^ 0, -(-x), (-1) * x.</item>
/// </list>
/// <para>
/// Arguments of commutative operations (Plus, Times) are sorted by node id when
/// computing the hash-consing key, so <c>a*b</c> and <c>b*a</c> share one node. The
/// argument order of the first occurrence is kept for code generation.
/// </para>
/// </remarks>
internal sealed class McDagBuilder
{
    private readonly Dictionary<string, McDagNode> _nodes
        = new Dictionary<string, McDagNode>();

    private readonly Dictionary<IMetaExpressionHeadSpecsFunction, IMetaExpressionComposite> _prototypes
        = new Dictionary<IMetaExpressionHeadSpecsFunction, IMetaExpressionComposite>();

    private int _nextId;


    public MetaContext Context { get; }

    public bool FoldConstants { get; }

    public int NodeCount
        => _nodes.Count;

    /// <summary>
    /// Number of node requests answered by an existing structurally-equal node
    /// </summary>
    public int SharedNodeHits { get; private set; }

    public int ConstantFoldCount { get; private set; }

    public int IdentityRewriteCount { get; private set; }


    public McDagBuilder(MetaContext context, bool foldConstants)
    {
        Context = context;
        FoldConstants = foldConstants;
    }


    public McDagNode Leaf(IMetaExpressionAtomic atomic)
    {
        if (atomic is IMetaExpressionVariableComputed)
            throw new InvalidOperationException("Computed variables must be inlined before creating DAG nodes");

        // Numbers are keyed by their text since equal numbers may be different objects
        // (e.g. numbers created directly by CAS converters)
        var key = atomic is IMetaExpressionNumber
            ? "#" + atomic
            : "$" + atomic.InternalName;

        if (_nodes.TryGetValue(key, out var node))
            return node;

        node = McDagNode.CreateLeaf(_nextId++, key, atomic);
        _nodes.Add(key, node);

        return node;
    }

    public McDagNode Number(double value)
    {
        if (value == Math.Truncate(value) && Math.Abs(value) <= int.MaxValue)
            return Leaf(Context.GetOrDefineLiteralNumber((int)value));

        return Leaf(Context.GetOrDefineLiteralNumber(value));
    }

    private IMetaExpressionComposite GetPrototype(IMetaExpressionHeadSpecsFunction headSpecs)
    {
        if (_prototypes.TryGetValue(headSpecs, out var prototype))
            return prototype;

        prototype = headSpecs.CreateFunction(Context);
        _prototypes.Add(headSpecs, prototype);

        return prototype;
    }

    public McDagNode Function(IMetaExpressionHeadSpecsFunction headSpecs, params McDagNode[] args)
    {
        return Composite(GetPrototype(headSpecs), args);
    }

    public McDagNode Plus(params McDagNode[] args)
    {
        return args.Length switch
        {
            0 => Number(0),
            1 => args[0],
            _ => Function(Context.FunctionHeadSpecsFactory.Plus, args)
        };
    }

    public McDagNode Times(params McDagNode[] args)
    {
        return args.Length switch
        {
            0 => Number(1),
            1 => args[0],
            _ => Function(Context.FunctionHeadSpecsFactory.Times, args)
        };
    }

    public McDagNode Subtract(McDagNode arg1, McDagNode arg2)
    {
        return Function(Context.FunctionHeadSpecsFactory.Subtract, arg1, arg2);
    }

    public McDagNode Negative(McDagNode arg)
    {
        return Function(Context.FunctionHeadSpecsFactory.Negative, arg);
    }

    /// <summary>
    /// Get or create a composite node with the same head as the given prototype
    /// expression and the given argument nodes
    /// </summary>
    public McDagNode Composite(IMetaExpressionComposite prototype, McDagNode[] args)
    {
        var head = prototype is IMetaExpressionFunction f
            ? f.FunctionHeadSpecs.FunctionName
            : prototype.HeadText;

        if (prototype is IMetaExpressionFunction)
        {
            var rewritten = TryRewrite(head, args);

            if (rewritten is not null)
                return rewritten;
        }

        var isCommutative =
            prototype is IMetaExpressionFunction &&
            head is MetaExpressionFunctionNames.Plus or MetaExpressionFunctionNames.Times;

        var key = ComputeKey(prototype, head, args, isCommutative);

        if (_nodes.TryGetValue(key, out var node))
        {
            SharedNodeHits++;
            return node;
        }

        node = McDagNode.CreateComposite(_nextId++, key, prototype, head, args);
        _nodes.Add(key, node);

        return node;
    }

    private static string ComputeKey(IMetaExpressionComposite prototype, string head, McDagNode[] args, bool isCommutative)
    {
        var s = new StringBuilder();

        s.Append(prototype is IMetaExpressionFunction ? "F:" : prototype.GetType().Name + ":")
            .Append(head)
            .Append('(');

        IEnumerable<int> ids = args.Select(a => a.Id);

        if (isCommutative)
            ids = ids.OrderBy(id => id);

        s.AppendJoin(',', ids).Append(')');

        return s.ToString();
    }

    private McDagNode Folded(double value)
    {
        ConstantFoldCount++;
        return Number(value);
    }

    private McDagNode Identity(McDagNode node)
    {
        IdentityRewriteCount++;
        return node;
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>
    /// Apply local rewrite rules. Returns null if no rule applies.
    /// </summary>
    private McDagNode? TryRewrite(string head, McDagNode[] args)
    {
        switch (head)
        {
            case MetaExpressionFunctionNames.Plus when args.Length >= 1:
                return TryRewritePlus(args);

            case MetaExpressionFunctionNames.Times when args.Length >= 1:
                return TryRewriteTimes(args);

            case MetaExpressionFunctionNames.Subtract when args.Length == 2:
            {
                var (a, b) = (args[0], args[1]);

                if (ReferenceEquals(a, b))
                    return Identity(Number(0));

                if (FoldConstants && a.IsLiteralNumber && b.IsLiteralNumber)
                    return Folded(a.LiteralValue - b.LiteralValue);

                if (b.IsLiteral(0))
                    return Identity(a);

                if (a.IsLiteral(0))
                    return Identity(Negative(b));

                // a - (-b) => a + b
                if (b.IsFunctionNamed(MetaExpressionFunctionNames.Negative))
                    return Identity(Plus(a, b.Args[0]));

                return null;
            }

            case MetaExpressionFunctionNames.Negative when args.Length == 1:
            {
                var a = args[0];

                if (a.IsFunctionNamed(MetaExpressionFunctionNames.Negative))
                    return Identity(a.Args[0]);

                if (FoldConstants && a.IsLiteralNumber)
                    return Folded(-a.LiteralValue);

                // -(a - b) => b - a
                if (a.IsFunctionNamed(MetaExpressionFunctionNames.Subtract) && a.Args.Count == 2)
                    return Identity(Subtract(a.Args[1], a.Args[0]));

                return null;
            }

            case MetaExpressionFunctionNames.Divide when args.Length == 2:
            {
                var (a, b) = (args[0], args[1]);

                if (b.IsLiteral(1))
                    return Identity(a);

                if (FoldConstants && a.IsLiteralNumber && b.IsLiteralNumber && b.LiteralValue != 0)
                {
                    var value = a.LiteralValue / b.LiteralValue;

                    if (IsFinite(value)) return Folded(value);
                }

                return null;
            }

            case MetaExpressionFunctionNames.Power when args.Length == 2:
            {
                var (a, b) = (args[0], args[1]);

                if (b.IsLiteral(1))
                    return Identity(a);

                if (b.IsLiteral(0))
                    return Identity(Number(1));

                if (FoldConstants && a.IsLiteralNumber && b.IsLiteralNumber)
                {
                    var value = Math.Pow(a.LiteralValue, b.LiteralValue);

                    if (IsFinite(value)) return Folded(value);
                }

                return null;
            }

            case MetaExpressionFunctionNames.Inverse when args.Length == 1:
            {
                var a = args[0];

                if (FoldConstants && a.IsLiteralNumber && a.LiteralValue != 0)
                    return Folded(1d / a.LiteralValue);

                return null;
            }
        }

        return null;
    }

    private McDagNode? TryRewritePlus(McDagNode[] args)
    {
        var changed = false;
        var literalCount = 0;
        var literalSum = 0d;
        var terms = new List<McDagNode>(args.Length);

        foreach (var arg in args)
        {
            if (arg.IsLiteral(0))
            {
                changed = true;
                continue;
            }

            if (FoldConstants && arg.IsLiteralNumber)
            {
                literalCount++;
                literalSum += arg.LiteralValue;
                continue;
            }

            terms.Add(arg);
        }

        if (literalCount > 1)
            changed = true;

        if (literalCount > 0 && literalSum != 0)
            terms.Insert(0, Number(literalSum));
        else if (literalCount > 0)
            changed = true;

        // a + (-b) + c + (-d) => (a + c) - (b + d), and (-a) + (-b) => -(a + b)
        if (terms.Count > 1 && terms.Any(IsNegation))
        {
            IdentityRewriteCount++;

            var positiveTerms = terms.Where(t => !IsNegation(t)).ToArray();
            var negativeTerms = terms.Where(IsNegation).Select(t => t.Args[0]).ToArray();

            return positiveTerms.Length == 0
                ? Negative(Plus(negativeTerms))
                : Subtract(Plus(positiveTerms), Plus(negativeTerms));
        }

        if (!changed && terms.Count == args.Length && terms.Count > 1)
            return null;

        if (literalCount > 1) ConstantFoldCount++;
        else IdentityRewriteCount++;

        return terms.Count switch
        {
            0 => Number(0),
            1 => terms[0],
            _ => terms.Count == args.Length && !changed ? null : Plus(terms.ToArray())
        };
    }

    private static bool IsNegation(McDagNode node)
    {
        return node.IsFunctionNamed(MetaExpressionFunctionNames.Negative) && node.Args.Count == 1;
    }

    private McDagNode? TryRewriteTimes(McDagNode[] args)
    {
        if (args.Any(a => a.IsLiteral(0)))
            return Identity(Number(0));

        // (-a) * b * (-c) => a * b * c, (-a) * b => -(a * b)
        if (args.Length > 1 && args.Any(IsNegation))
        {
            IdentityRewriteCount++;

            var negationCount = args.Count(IsNegation);
            var product = Times(args.Select(a => IsNegation(a) ? a.Args[0] : a).ToArray());

            return negationCount % 2 == 0 ? product : Negative(product);
        }

        var changed = false;
        var literalCount = 0;
        var literalProduct = 1d;
        var factors = new List<McDagNode>(args.Length);

        foreach (var arg in args)
        {
            if (arg.IsLiteral(1))
            {
                changed = true;
                continue;
            }

            if (FoldConstants && arg.IsLiteralNumber)
            {
                literalCount++;
                literalProduct *= arg.LiteralValue;
                continue;
            }

            factors.Add(arg);
        }

        if (literalCount > 1)
            changed = true;

        // (-1) * x => -x
        if (literalCount > 0 && literalProduct == -1 && factors.Count == 1)
            return Identity(Negative(factors[0]));

        if (literalCount > 0 && literalProduct != 1)
            factors.Insert(0, Number(literalProduct));
        else if (literalCount > 0)
            changed = true;

        if (!changed && factors.Count > 1)
            return null;

        if (literalCount > 1) ConstantFoldCount++;
        else IdentityRewriteCount++;

        return factors.Count switch
        {
            0 => Number(1),
            1 => factors[0],
            _ => Times(factors.ToArray())
        };
    }
}
