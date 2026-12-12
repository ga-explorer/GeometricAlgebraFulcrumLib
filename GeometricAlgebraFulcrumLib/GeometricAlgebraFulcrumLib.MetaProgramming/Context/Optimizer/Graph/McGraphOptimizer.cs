using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Variables;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Graph;

/// <summary>
/// The graph-based optimizer of a <see cref="MetaContext"/>.
/// </summary>
/// <remarks>
/// <para>The pipeline runs these stages, in order:</para>
/// <list type="number">
/// <item><b>Dead-code elimination.</b> Only computed variables that outputs depend on
/// are kept; nothing else is ever sent to the CAS.</item>
/// <item><b>CAS simplification.</b> Each live computed variable's RHS is simplified
/// once (other variables are opaque symbols), with results memoized by expression
/// text in <see cref="MetaContext.SimplificationCache"/>.</item>
/// <item><b>Lifting into a hash-consed DAG.</b> Variables are inlined (copy
/// propagation), structurally equal sub-expressions become one node (common
/// sub-expression elimination), and constant folding plus algebraic identities are
/// applied while nodes are created (see <see cref="McDagBuilder"/>).</item>
/// <item><b>Linear combination</b> of single-use sums/differences/negations
/// (see <see cref="McDagLinearCombiner"/>).</item>
/// <item><b>Three-address reshaping</b> of n-ary sums and products into binary
/// chains, only when <see cref="MetaContextOptions.ReduceLowLevelRhsSubExpressions"/>
/// is set.</item>
/// <item><b>Lowering and scheduling.</b> A node gets a temp variable when it is used
/// more than once (or always, in three-address mode); everything else is inlined into
/// its single user. Outputs are emitted in the same order as before (cheapest first,
/// unless <see cref="MetaContextOptions.FixOutputComputationsOrder"/>), each preceded
/// by the temps it needs, so temps are computed just before their first use.</item>
/// <item><b>CAS refinement</b> (optional): each final RHS is simplified once more and
/// the result is kept only if it needs fewer computations.</item>
/// <item><b>Finalization.</b> Dependency data, computation order and temp naming
/// are rebuilt, without any further CAS calls.</item>
/// </list>
/// </remarks>
internal sealed class McGraphOptimizer :
    MetaContextProcessorBase
{
    public static void Process(MetaContext context, MetaContextOptimizationReport report)
    {
        var optimizer = new McGraphOptimizer(context, report);

        optimizer.BeginProcessing();
    }


    private readonly MetaContextOptimizationReport _report;

    private readonly McDagBuilder _builder;

    private readonly Dictionary<IMetaExpressionVariableComputed, McDagNode> _variableNodes
        = new Dictionary<IMetaExpressionVariableComputed, McDagNode>();

    private readonly HashSet<IMetaExpressionVariableComputed> _variablesInProgress
        = new HashSet<IMetaExpressionVariableComputed>();

    private IMetaExpressionVariableComputed[] _outputVariables
        = Array.Empty<IMetaExpressionVariableComputed>();

    private IMetaExpressionVariableComputed[] _liveVariables
        = Array.Empty<IMetaExpressionVariableComputed>();

    private McDagNode[] _roots
        = Array.Empty<McDagNode>();

    private MetaContextOptions Options
        => Context.ContextOptions;


    private McGraphOptimizer(MetaContext context, MetaContextOptimizationReport report)
        : base(context)
    {
        _report = report;
        _builder = new McDagBuilder(context, context.ContextOptions.PropagateConstants);
    }


    /// <summary>
    /// Find all computed variables the outputs depend on, in computation order
    /// </summary>
    private int SelectLiveVariables()
    {
        _outputVariables = Context.GetOutputVariables().ToArray();

        var liveSet = new HashSet<IMetaExpressionVariableComputed>();
        var stack = new Stack<IMetaExpressionVariableComputed>(_outputVariables);

        while (stack.Count > 0)
        {
            var variable = stack.Pop();

            if (!liveSet.Add(variable))
                continue;

            foreach (var rhsVariable in variable.RhsComputedVariables)
                stack.Push(rhsVariable);
        }

        _liveVariables =
            Context
                .GetComputedVariables()
                .Where(liveSet.Contains)
                .ToArray();

        return Context.GetComputedVariables().Count() - _liveVariables.Length;
    }

    /// <summary>
    /// Simplify the RHS of each live computed variable once using the CAS
    /// </summary>
    private void SimplifyLiveVariables()
    {
        foreach (var variable in _liveVariables)
        {
            // Propagate computed variables holding a number into this RHS before
            // simplification, so the CAS can fold them
            var numberVariables =
                variable
                    .RhsComputedVariables
                    .Where(v => v.RhsExpression is IMetaExpressionNumber)
                    .ToArray();

            foreach (var numberVariable in numberVariables)
                variable.ReplaceRhsVariable(numberVariable.InternalName, numberVariable.RhsExpression);

            variable.SimplifyRhsExpression();
        }
    }

    private McDagNode Lift(IMetaExpression expr)
    {
        return expr switch
        {
            IMetaExpressionVariableComputed variable =>
                LiftVariable(variable),

            IMetaExpressionAtomic atomic =>
                _builder.Leaf(atomic),

            IMetaExpressionComposite composite =>
                _builder.Composite(
                    composite,
                    composite.Arguments.Select(Lift).ToArray()
                ),

            _ => throw new InvalidOperationException(
                $"Unsupported expression type {expr.GetType().Name}"
            )
        };
    }

    private McDagNode LiftVariable(IMetaExpressionVariableComputed variable)
    {
        if (_variableNodes.TryGetValue(variable, out var node))
            return node;

        if (!_variablesInProgress.Add(variable))
            throw new InvalidOperationException(
                $"Cyclic dependency detected for computed variable {variable.InternalName}"
            );

        node = Lift(variable.RhsExpression);

        _variablesInProgress.Remove(variable);
        _variableNodes.Add(variable, node);

        return node;
    }

    private void LiftToGraph()
    {
        // Lift in computation order so that recursion depth stays small
        foreach (var variable in _liveVariables)
            LiftVariable(variable);

        _roots = _outputVariables.Select(v => _variableNodes[v]).ToArray();
    }

    /// <summary>
    /// Count, for each node reachable from the roots, the number of references from
    /// parent nodes and from roots
    /// </summary>
    private static (Dictionary<McDagNode, int> parentRefs, Dictionary<McDagNode, int> rootRefs) CountUses(IEnumerable<McDagNode> roots)
    {
        var parentRefs = new Dictionary<McDagNode, int>();
        var rootRefs = new Dictionary<McDagNode, int>();
        var visited = new HashSet<McDagNode>();
        var stack = new Stack<McDagNode>();

        foreach (var root in roots)
        {
            rootRefs[root] = rootRefs.GetValueOrDefault(root) + 1;
            stack.Push(root);
        }

        while (stack.Count > 0)
        {
            var node = stack.Pop();

            if (!visited.Add(node))
                continue;

            foreach (var arg in node.Args)
            {
                parentRefs[arg] = parentRefs.GetValueOrDefault(arg) + 1;

                if (!visited.Contains(arg))
                    stack.Push(arg);
            }
        }

        foreach (var node in visited)
            parentRefs.TryAdd(node, 0);

        return (parentRefs, rootRefs);
    }

    private static Dictionary<McDagNode, int> CountTotalUses(IEnumerable<McDagNode> roots)
    {
        var (parentRefs, rootRefs) = CountUses(roots);

        foreach (var (node, count) in rootRefs)
            parentRefs[node] += count;

        return parentRefs;
    }

    private static int GraphCost(IEnumerable<McDagNode> roots)
    {
        var (parentRefs, _) = CountUses(roots);

        return parentRefs.Keys.Sum(n => n.LocalCost);
    }

    private string CombineLinearSubExpressions()
    {
        var combiner = new McDagLinearCombiner(_builder, CountTotalUses(_roots));

        _roots = _roots.Select(combiner.Map).ToArray();

        return $"{combiner.RewriteCount} sums rewritten, {combiner.SavedOperations} operations saved";
    }

    /// <summary>
    /// Reshape n-ary sums and products into left-associative binary chains, so that
    /// each temp holds a single operation (three-address code)
    /// </summary>
    private void ReshapeToBinaryOperations()
    {
        var map = new Dictionary<McDagNode, McDagNode>();

        McDagNode Map(McDagNode node)
        {
            if (map.TryGetValue(node, out var result))
                return result;

            if (node.IsLeaf)
                result = node;

            else
            {
                var args = node.Args.Select(Map).ToArray();
                var isAssociative =
                    node.IsFunction &&
                    node.Head is MetaExpressionFunctionNames.Plus or MetaExpressionFunctionNames.Times;

                if (isAssociative && args.Length > 2)
                {
                    result = _builder.Composite(node.Prototype!, new[] { args[0], args[1] });

                    for (var i = 2; i < args.Length; i++)
                        result = _builder.Composite(node.Prototype!, new[] { result, args[i] });
                }
                else
                    result = _builder.Composite(node.Prototype!, args);
            }

            map.Add(node, result);

            return result;
        }

        _roots = _roots.Select(Map).ToArray();
    }

    private sealed class LoweringState
    {
        public required Dictionary<McDagNode, int> ParentRefs { get; init; }

        public required Dictionary<McDagNode, int> RootRefs { get; init; }

        public required bool ThreeAddressMode { get; init; }

        public Dictionary<McDagNode, IMetaExpressionVariableComputed> Temps { get; }
            = new Dictionary<McDagNode, IMetaExpressionVariableComputed>();

        public List<IMetaExpressionVariableComputed> ComputedVariables { get; }
            = new List<IMetaExpressionVariableComputed>();

        public bool IsMaterialized(McDagNode node)
        {
            if (!node.IsComposite || node.IsCheap)
                return false;

            var parentRefs = ParentRefs.GetValueOrDefault(node);
            var rootRefs = RootRefs.GetValueOrDefault(node);

            if (parentRefs + rootRefs >= 2)
                return true;

            // Three-address mode: every operation over other operations gets its own
            // temp. Operations over leaves only (like a * b) stay inline in their single
            // user, as the legacy pipeline did when merging simple sub-expressions.
            return ThreeAddressMode && 
                   parentRefs >= 1 && 
                   node.Args.Any(arg => arg.IsComposite);
        }
    }

    private IMetaExpression LowerExpression(McDagNode node, LoweringState state, bool isDefinition)
    {
        if (node.IsLeaf)
            return node.Atomic!;

        if (!isDefinition && state.IsMaterialized(node))
            return GetOrDefineTemp(node, state);

        return node.Prototype!.GetExpressionCopy(
            node.Args.Select(arg => LowerExpression(arg, state, false)).ToArray()
        );
    }

    private IMetaExpressionVariableComputed GetOrDefineTemp(McDagNode node, LoweringState state)
    {
        if (state.Temps.TryGetValue(node, out var temp))
            return temp;

        // Lowering the definition first emits all temps it needs (post-order)
        var rhsExpression = LowerExpression(node, state, true);

        temp = Context.DefineSubExpressionVariable(rhsExpression, false);
        ((MetaExpressionVariableComputed)temp).SetRhsExpression(rhsExpression, true);

        state.Temps.Add(node, temp);
        state.ComputedVariables.Add(temp);

        return temp;
    }

    private string LowerAndSchedule()
    {
        var (parentRefs, rootRefs) = CountUses(_roots);

        var state = new LoweringState
        {
            ParentRefs = parentRefs,
            RootRefs = rootRefs,
            ThreeAddressMode = Options.ReduceLowLevelRhsSubExpressions
        };

        var outputs =
            _outputVariables
                .Select((variable, index) => (Variable: variable, Root: _roots[index]));

        // Keep the legacy output ordering: cheapest outputs first unless the user
        // asked for a fixed order
        outputs = Options.FixOutputComputationsOrder
            ? outputs.OrderBy(o => o.Variable.AtomicExpressionId)
            : outputs.OrderBy(o => o.Root.Height).ThenBy(o => o.Variable.AtomicExpressionId);

        foreach (var (variable, root) in outputs.ToArray())
        {
            var rhsExpression = state.IsMaterialized(root)
                ? GetOrDefineTemp(root, state)
                : LowerExpression(root, state, true);

            ((MetaExpressionVariableComputed)variable).SetRhsExpression(rhsExpression, true);

            state.ComputedVariables.Add(variable);
        }

        // The context orders computed variables by their computation order
        for (var i = 0; i < state.ComputedVariables.Count; i++)
            state.ComputedVariables[i].SetComputationOrder(i);

        Context.ResetComputedVariables(state.ComputedVariables);

        return $"{state.Temps.Count} temps, {_outputVariables.Length} outputs";
    }

    private string RefineWithCas()
    {
        var acceptedCount = 0;

        foreach (var variable in Context.GetComputedVariables().ToArray())
        {
            var rhsExpression = variable.RhsExpression;

            if (rhsExpression.IsAtomic || rhsExpression.ComputationsCount < 2)
                continue;

            var candidate = Context.SimplifyExpression(rhsExpression);

            if (candidate.ComputationsCount >= rhsExpression.ComputationsCount)
                continue;

            ((MetaExpressionVariableComputed)variable).SetRhsExpression(candidate, true);
            acceptedCount++;
        }

        return $"{acceptedCount} expressions improved";
    }

    private void FinalizeContext()
    {
        McOptDependencyUpdate.Process(Context);

        var nameIndex = 0;
        foreach (var tempVariable in Context.GetIntermediateVariables())
            tempVariable.SetReuseInfo(false, nameIndex++);
    }

    protected override void BeginProcessing()
    {
        _report.RunStage(
            "Dead-code elimination",
            SelectLiveVariables,
            removed => $"{_liveVariables.Length} live, {removed} dead computed variables"
        );

        _report.RunStage(
            "Simplify RHS expressions (CAS, memoized)",
            SimplifyLiveVariables,
            () => $"{_liveVariables.Length} expressions"
        );

        _report.RunStage(
            "Lift to DAG (CSE, constant folding, identities)",
            LiftToGraph,
            () => $"{_builder.NodeCount} nodes, {_builder.SharedNodeHits} shared, {_builder.ConstantFoldCount} folds, {_builder.IdentityRewriteCount} identities, cost {GraphCost(_roots)}"
        );

        if (Options.CombineLinearSubExpressions)
            _report.RunStage(
                "Combine linear sub-expressions",
                CombineLinearSubExpressions,
                details => $"{details}, cost {GraphCost(_roots)}"
            );

        if (Options.ReduceLowLevelRhsSubExpressions)
            _report.RunStage(
                "Reshape to binary operations",
                ReshapeToBinaryOperations,
                () => $"cost {GraphCost(_roots)}"
            );

        _report.RunStage(
            "Lower and schedule",
            LowerAndSchedule,
            details => details
        );

        if (Options.RefineFinalExpressionsWithCas && Options.SimplifyLowLevelRhsValues)
            _report.RunStage(
                "Refine final expressions (CAS, memoized)",
                RefineWithCas,
                details => details
            );

        _report.RunStage(
            "Finalize dependencies and naming",
            FinalizeContext
        );
    }
}
