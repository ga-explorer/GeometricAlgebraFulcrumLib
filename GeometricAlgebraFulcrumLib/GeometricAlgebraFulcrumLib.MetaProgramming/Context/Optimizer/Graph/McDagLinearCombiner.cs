using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

/// <summary>
/// Combines linear sub-expressions: a sum/difference/negation/integer multiple whose
/// single-use linear children are expanded into one linear combination
/// <c>c0 + c1*x1 + c2*x2 + ...</c> with like terms collected.
/// </summary>
/// <remarks>
/// <para>
/// This replaces the legacy "merge affine sub-expressions" and "merge simple
/// sub-expressions" steps. Those steps substituted a variable into all its dependents
/// and asked the CAS to re-simplify each of them, which duplicated work when the
/// variable had several users and cost several CAS calls per variable.
/// </para>
/// <para>
/// Here only children with a single use are absorbed (so no work is ever duplicated),
/// coefficients are combined exactly (integers only), no CAS call is needed, and a
/// rewrite is kept only if it needs strictly fewer operations than the original.
/// Typical wins are cancellations such as <c>(a + b) - b =&gt; a</c> and
/// <c>a + (-1)*b =&gt; a - b</c> across former variable boundaries.
/// </para>
/// </remarks>
internal sealed class McDagLinearCombiner
{
    private const long MaxCoefficient = 1L << 31;

    private readonly McDagBuilder _builder;

    private readonly IReadOnlyDictionary<McDagNode, int> _useCounts;

    private readonly Dictionary<McDagNode, McDagNode> _map
        = new Dictionary<McDagNode, McDagNode>();


    public int RewriteCount { get; private set; }

    public int SavedOperations { get; private set; }


    public McDagLinearCombiner(McDagBuilder builder, IReadOnlyDictionary<McDagNode, int> useCounts)
    {
        _builder = builder;
        _useCounts = useCounts;
    }


    private static bool IsIntegralLiteral(McDagNode node)
    {
        return node.IsLiteralNumber &&
               node.LiteralValue == Math.Truncate(node.LiteralValue) &&
               Math.Abs(node.LiteralValue) < MaxCoefficient;
    }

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

    private sealed class LinearForm
    {
        public readonly List<McDagNode> Atoms = new List<McDagNode>();

        public readonly Dictionary<McDagNode, long> Coefficients = new Dictionary<McDagNode, long>();

        public long Constant;

        public int AbsorbedCost;

        public bool IsValid = true;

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

    private const int MaxExpandedTerms = 64;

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

    private static int GetCost(LinearForm form)
    {
        var terms = form.Atoms.Count(a => form.Coefficients[a] != 0);
        var termCount = terms + (form.Constant != 0 ? 1 : 0);
        var multiplications = form.Atoms.Count(a => Math.Abs(form.Coefficients[a]) > 1);

        return Math.Max(0, termCount - 1) + multiplications;
    }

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
