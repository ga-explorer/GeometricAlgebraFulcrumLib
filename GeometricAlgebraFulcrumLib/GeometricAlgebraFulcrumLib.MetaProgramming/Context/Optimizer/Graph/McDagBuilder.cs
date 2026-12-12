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
/// <para>
/// Every node request goes through <see cref="Composite"/> (or <see cref="Leaf"/>):
/// the rewrite rules are tried first, then the structural key of the result is looked
/// up, so a structurally equal node is returned if one exists. Because arguments are
/// built before their parents, rules always see simplified arguments (bottom-up).
/// </para>
/// <para>Rewrite rules (function nodes only):</para>
/// <list type="bullet">
/// <item><b>Constant folding</b> of arithmetic on literal numbers, only when
/// <see cref="MetaContextOptions.PropagateConstants"/> is true. Folding uses IEEE
/// double arithmetic, exactly like the generated code would at run time, and is
/// skipped when the result is not finite.</item>
/// <item><b>Plus</b>: drop zeros, fold literals, and normalize signs: a sum with
/// negated terms becomes <c>Subtract(Plus(positive), Plus(negated))</c>, or
/// <c>Negative(Plus(negated))</c> when all terms are negated.</item>
/// <item><b>Times</b>: a zero factor gives 0; negations are pulled out (an odd count
/// negates the product); literals are folded; 1 is dropped; <c>(-1) * x</c> becomes
/// <c>-x</c>.</item>
/// <item><b>Subtract</b>: <c>x - x = 0</c>, <c>x - 0 = x</c>, <c>0 - x = -x</c>,
/// <c>a - (-b) = a + b</c>, literal folding.</item>
/// <item><b>Negative</b>: <c>-(-x) = x</c>, <c>-(a - b) = b - a</c>, literal folding.</item>
/// <item><b>Divide</b>: <c>x / 1 = x</c>, literal folding.</item>
/// <item><b>Power</b>: <c>x ^ 1 = x</c>, <c>x ^ 0 = 1</c>, literal folding.</item>
/// <item><b>Inverse</b>: literal folding.</item>
/// </list>
/// <para>
/// Arguments of commutative operations (Plus, Times) are sorted by node id when
/// computing the hash-consing key, so <c>a*b</c> and <c>b*a</c> share one node. The
/// argument order of the first occurrence is kept for code generation.
/// </para>
/// <para>
/// A builder belongs to one optimizer run and one context; it is not thread safe.
/// </para>
/// </remarks>
internal sealed class McDagBuilder
{
    private readonly Dictionary<string, McDagNode> _nodes
        = new Dictionary<string, McDagNode>();

    private readonly Dictionary<IMetaExpressionHeadSpecsFunction, IMetaExpressionComposite> _prototypes
        = new Dictionary<IMetaExpressionHeadSpecsFunction, IMetaExpressionComposite>();

    private int _nextId;


    /// <summary>
    /// The context whose numbers and function heads are used to build nodes
    /// </summary>
    public MetaContext Context { get; }

    /// <summary>
    /// True if literal arithmetic is folded (<see cref="MetaContextOptions.PropagateConstants"/>)
    /// </summary>
    public bool FoldConstants { get; }

    /// <summary>
    /// Number of distinct nodes created so far
    /// </summary>
    public int NodeCount
        => _nodes.Count;

    /// <summary>
    /// Number of node requests answered by an existing structurally-equal node
    /// </summary>
    public int SharedNodeHits { get; private set; }

    /// <summary>
    /// Number of constant folding rewrites applied
    /// </summary>
    public int ConstantFoldCount { get; private set; }

    /// <summary>
    /// Number of algebraic identity and sign normalization rewrites applied
    /// </summary>
    public int IdentityRewriteCount { get; private set; }


    /// <param name="context">The context being optimized</param>
    /// <param name="foldConstants">Fold arithmetic on literal numbers</param>
    public McDagBuilder(MetaContext context, bool foldConstants)
    {
        Context = context;
        FoldConstants = foldConstants;
    }


    /// <summary>
    /// Get or create the leaf node of a number or parameter variable. Numbers are
    /// matched by text, parameters by name.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// If <paramref name="atomic"/> is a computed variable; computed variables must be
    /// replaced by the node of their RHS (see <see cref="McGraphOptimizer"/>)
    /// </exception>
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

    /// <summary>
    /// Get or create a literal number leaf; integral values become integer literals
    /// </summary>
    public McDagNode Number(double value)
    {
        if (value == Math.Truncate(value) && Math.Abs(value) <= int.MaxValue)
            return Leaf(Context.GetOrDefineLiteralNumber((int)value));

        return Leaf(Context.GetOrDefineLiteralNumber(value));
    }

    /// <summary>
    /// One empty function expression per head, used as the template of function nodes
    /// </summary>
    private IMetaExpressionComposite GetPrototype(IMetaExpressionHeadSpecsFunction headSpecs)
    {
        if (_prototypes.TryGetValue(headSpecs, out var prototype))
            return prototype;

        prototype = headSpecs.CreateFunction(Context);
        _prototypes.Add(headSpecs, prototype);

        return prototype;
    }

    /// <summary>
    /// Get or create a function node (rewrite rules apply)
    /// </summary>
    public McDagNode Function(IMetaExpressionHeadSpecsFunction headSpecs, params McDagNode[] args)
    {
        return Composite(GetPrototype(headSpecs), args);
    }

    /// <summary>
    /// A sum; 0 for no arguments and the argument itself for one argument
    /// </summary>
    public McDagNode Plus(params McDagNode[] args)
    {
        return args.Length switch
        {
            0 => Number(0),
            1 => args[0],
            _ => Function(Context.FunctionHeadSpecsFactory.Plus, args)
        };
    }

    /// <summary>
    /// A product; 1 for no arguments and the argument itself for one argument
    /// </summary>
    public McDagNode Times(params McDagNode[] args)
    {
        return args.Length switch
        {
            0 => Number(1),
            1 => args[0],
            _ => Function(Context.FunctionHeadSpecsFactory.Times, args)
        };
    }

    /// <summary>
    /// The difference <c>arg1 - arg2</c>
    /// </summary>
    public McDagNode Subtract(McDagNode arg1, McDagNode arg2)
    {
        return Function(Context.FunctionHeadSpecsFactory.Subtract, arg1, arg2);
    }

    /// <summary>
    /// The negation <c>-arg</c>
    /// </summary>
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

    /// <summary>
    /// The hash-consing key of a composite: head plus argument ids, sorted for
    /// commutative heads
    /// </summary>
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

    /// <summary>
    /// A literal produced by constant folding (counted in <see cref="ConstantFoldCount"/>)
    /// </summary>
    private McDagNode Folded(double value)
    {
        ConstantFoldCount++;
        return Number(value);
    }

    /// <summary>
    /// A node produced by an identity rewrite (counted in <see cref="IdentityRewriteCount"/>)
    /// </summary>
    private McDagNode Identity(McDagNode node)
    {
        IdentityRewriteCount++;
        return node;
    }

    /// <summary>
    /// Folding is only done when the result is a finite number
    /// </summary>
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

    /// <summary>
    /// Plus rules: drop zeros, fold literals, normalize signs
    /// </summary>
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

    /// <summary>
    /// True for <c>Negative[x]</c>
    /// </summary>
    private static bool IsNegation(McDagNode node)
    {
        return node.IsFunctionNamed(MetaExpressionFunctionNames.Negative) && node.Args.Count == 1;
    }

    /// <summary>
    /// Times rules: zero factor, pull out negations, fold literals, drop 1, <c>(-1) * x = -x</c>
    /// </summary>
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
