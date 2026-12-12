using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

/// <summary>
/// Combines linear sub-expressions: a sum, difference, negation or integer multiple
/// is expanded through its linear children into one linear combination
/// <c>c0 + c1*x1 + c2*x2 + ...</c> with like terms collected, and rebuilt when that
/// needs fewer operations.
/// </summary>
/// <remarks>
/// <para>
/// Linear nodes are <c>Plus</c>, <c>Subtract</c>, <c>Negative</c> and
/// <c>Times[k, x]</c> with an integer literal <c>k</c>. Coefficients are exact
/// 64-bit integers (bounded by 2^31), so no rounding can occur, and no CAS call is
/// needed.
/// </para>
/// <para>
/// Each linear node is tried twice. The first attempt absorbs only children with a
/// single use, so no work is ever duplicated. The second attempt also looks through
/// shared children; their operations are still needed by their other users, so it
/// only pays off when terms cancel, as in <c>(x + y) - y =&gt; x</c> where
/// <c>x + y</c> is used elsewhere. The better attempt is kept, and only if it saves at
/// least one operation.
/// </para>
/// <para>
/// The result is rebuilt in sign-normalized form: <c>Plus(positive terms)</c>,
/// <c>Subtract(Plus(positive), Plus(negative))</c>, or
/// <c>Negative(Plus(negative))</c>. Expansion stops (and the node is left alone)
/// beyond <see cref="MaxExpandedTerms"/> terms.
/// </para>
/// </remarks>
internal sealed class McDagLinearCombiner
{
    /// <summary>
    /// Coefficients and constants must stay below this magnitude
    /// </summary>
    private const long MaxCoefficient = 1L << 31;

    private readonly McDagBuilder _builder;

    private readonly IReadOnlyDictionary<McDagNode, int> _useCounts;

    private readonly Dictionary<McDagNode, McDagNode> _map
        = new Dictionary<McDagNode, McDagNode>();


    /// <summary>
    /// Number of nodes rewritten
    /// </summary>
    public int RewriteCount { get; private set; }

    /// <summary>
    /// Operations saved by the rewrites (estimated with <see cref="McDagNode.LocalCost"/>)
    /// </summary>
    public int SavedOperations { get; private set; }


    /// <param name="builder">The builder used to create the rewritten nodes</param>
    /// <param name="useCounts">Number of uses of each node in the graph (parents plus roots)</param>
    public McDagLinearCombiner(McDagBuilder builder, IReadOnlyDictionary<McDagNode, int> useCounts)
    {
        _builder = builder;
        _useCounts = useCounts;
    }


    /// <summary>
    /// True for integer-valued literals small enough to be coefficients
    /// </summary>
    private static bool IsIntegralLiteral(McDagNode node)
    {
        return node.IsLiteralNumber &&
               node.LiteralValue == Math.Truncate(node.LiteralValue) &&
               Math.Abs(node.LiteralValue) < MaxCoefficient;
    }

    /// <summary>
    /// True for Plus, Subtract, Negative and <c>Times[k, x]</c> with an integer literal k
    /// </summary>
    private static bool IsLinearNode(McDagNode node)
    {
        if (!node.IsComposite || !node.IsFunction)
            return false;

        return node.Head switch
        {
            MetaExpressionFunctionNames.Plus => node.Args.Count >= 2,
            MetaExpressionFunctionNames.Subtract => node.Args.Count == 2,
            MetaExpressionFunctionNames.Negative => node.Args.Count == 1,
            MetaExpressionFunctionNames.Times =>
                node.Args.Count == 2 && IsIntegralLiteral(node.Args[0]) && !node.Args[1].IsLiteralNumber,
            _ => false
        };
    }

    /// <summary>
    /// The rewritten form of <paramref name="node"/> (memoized). Leaves map to
    /// themselves; other nodes are rebuilt from their mapped arguments.
    /// </summary>
    public McDagNode Map(McDagNode node)
    {
        if (_map.TryGetValue(node, out var result))
            return result;

        if (node.IsLeaf)
            result = node;

        else if (!IsLinearNode(node) || !TryCombine(node, out result))
            result = _builder.Composite(
                node.Prototype!,
                node.Args.Select(Map).ToArray()
            );

        _map.Add(node, result);

        return result;
    }

    /// <summary>
    /// A linear combination being collected: atoms in first-seen order, their integer
    /// coefficients, an integer constant, and the cost of the absorbed nodes
    /// </summary>
    private sealed class LinearForm
    {
        /// <summary>Atoms (non-expanded nodes) in first-seen order</summary>
        public readonly List<McDagNode> Atoms = new List<McDagNode>();

        /// <summary>The integer coefficient of each atom</summary>
        public readonly Dictionary<McDagNode, long> Coefficients = new Dictionary<McDagNode, long>();

        /// <summary>The integer constant term</summary>
        public long Constant;

        /// <summary>Operations of the expanded nodes that the rewrite would remove</summary>
        public int AbsorbedCost;

        /// <summary>False once a limit is exceeded or a node cannot be expanded</summary>
        public bool IsValid = true;

        /// <summary>Add <c>coefficient * atom</c>, collecting like terms</summary>
        public void AddTerm(McDagNode atom, long coefficient)
        {
            if (Coefficients.TryGetValue(atom, out var c))
                Coefficients[atom] = c + coefficient;
            else
            {
                Atoms.Add(atom);
                Coefficients.Add(atom, coefficient);
            }

            if (Math.Abs(Coefficients[atom]) >= MaxCoefficient)
                IsValid = false;
        }
    }

    /// <summary>
    /// Expansion gives up beyond this many distinct atoms
    /// </summary>
    private const int MaxExpandedTerms = 64;

    /// <summary>
    /// Add <c>scale * node</c> to <paramref name="form"/>, expanding through linear
    /// nodes that may be absorbed
    /// </summary>
    /// <param name="node">The node to add</param>
    /// <param name="scale">Its integer coefficient</param>
    /// <param name="form">The form being collected</param>
    /// <param name="isRoot">True for the node being rewritten (always expanded)</param>
    /// <param name="expandShared">Also expand linear children that have other uses</param>
    private void Expand(McDagNode node, long scale, LinearForm form, bool isRoot, bool expandShared)
    {
        if (!form.IsValid) return;

        if (form.Atoms.Count > MaxExpandedTerms)
        {
            form.IsValid = false;
            return;
        }

        if (IsIntegralLiteral(node))
        {
            form.Constant += scale * (long)node.LiteralValue;

            if (Math.Abs(form.Constant) >= MaxCoefficient)
                form.IsValid = false;

            return;
        }

        var isSingleUse =
            _useCounts.TryGetValue(node, out var useCount) && useCount == 1;

        var absorb =
            isRoot ||
            (IsLinearNode(node) && (isSingleUse || expandShared));

        if (!absorb)
        {
            form.AddTerm(node, scale);
            return;
        }

        // A shared node is still computed for its other users, so expanding it
        // here saves nothing by itself; it only pays off through cancellations
        if (isRoot || isSingleUse)
            form.AbsorbedCost += node.LocalCost;

        switch (node.Head)
        {
            case MetaExpressionFunctionNames.Plus:
                foreach (var arg in node.Args)
                    Expand(arg, scale, form, false, expandShared);
                break;

            case MetaExpressionFunctionNames.Subtract:
                Expand(node.Args[0], scale, form, false, expandShared);
                Expand(node.Args[1], -scale, form, false, expandShared);
                break;

            case MetaExpressionFunctionNames.Negative:
                Expand(node.Args[0], -scale, form, false, expandShared);
                break;

            case MetaExpressionFunctionNames.Times:
                Expand(node.Args[1], scale * (long)node.Args[0].LiteralValue, form, false, expandShared);
                break;

            default:
                form.IsValid = false;
                break;
        }
    }

    /// <summary>
    /// Operations needed to compute a form: one addition per extra term, plus one
    /// multiplication per coefficient other than 1 or -1
    /// </summary>
    private static int GetCost(LinearForm form)
    {
        var terms = form.Atoms.Count(a => form.Coefficients[a] != 0);
        var termCount = terms + (form.Constant != 0 ? 1 : 0);
        var multiplications = form.Atoms.Count(a => Math.Abs(form.Coefficients[a]) > 1);

        return Math.Max(0, termCount - 1) + multiplications;
    }

    /// <summary>
    /// Try both expansion attempts on a linear node and rebuild it if that saves operations
    /// </summary>
    /// <returns>True if <paramref name="result"/> is a cheaper rewrite of <paramref name="node"/></returns>
    private bool TryCombine(McDagNode node, out McDagNode result)
    {
        result = node;

        // First attempt: absorb only single-use linear children (never duplicates work)
        var form = new LinearForm();
        Expand(node, 1, form, true, false);

        var gain = form.IsValid ? form.AbsorbedCost - GetCost(form) : 0;

        // Second attempt: also look through shared linear children, which pays off
        // only when terms cancel (e.g. (x + y) - y where x + y is used elsewhere)
        var sharedForm = new LinearForm();
        Expand(node, 1, sharedForm, true, true);

        if (sharedForm.IsValid && sharedForm.AbsorbedCost - GetCost(sharedForm) > gain)
        {
            form = sharedForm;
            gain = sharedForm.AbsorbedCost - GetCost(sharedForm);
        }

        if (!form.IsValid || gain <= 0)
            return false;

        var terms =
            form.Atoms
                .Where(a => form.Coefficients[a] != 0)
                .Select(a => (Atom: a, Coefficient: form.Coefficients[a]))
                .ToArray();

        var newCost = GetCost(form);

        var positiveTerms = new List<McDagNode>();
        var negativeTerms = new List<McDagNode>();

        if (form.Constant > 0)
            positiveTerms.Add(_builder.Number(form.Constant));
        else if (form.Constant < 0)
            negativeTerms.Add(_builder.Number(-form.Constant));

        foreach (var (atom, coefficient) in terms)
        {
            var mappedAtom = Map(atom);
            var absCoefficient = Math.Abs(coefficient);

            var term = absCoefficient == 1
                ? mappedAtom
                : _builder.Times(_builder.Number(absCoefficient), mappedAtom);

            if (coefficient > 0)
                positiveTerms.Add(term);
            else
                negativeTerms.Add(term);
        }

        if (positiveTerms.Count == 0 && negativeTerms.Count == 0)
            result = _builder.Number(0);

        else if (negativeTerms.Count == 0)
            result = _builder.Plus(positiveTerms.ToArray());

        else if (positiveTerms.Count == 0)
            result = _builder.Negative(_builder.Plus(negativeTerms.ToArray()));

        else
            result = _builder.Subtract(
                _builder.Plus(positiveTerms.ToArray()),
                _builder.Plus(negativeTerms.ToArray())
            );

        RewriteCount++;
        SavedOperations += form.AbsorbedCost - newCost;

        return true;
    }
}
