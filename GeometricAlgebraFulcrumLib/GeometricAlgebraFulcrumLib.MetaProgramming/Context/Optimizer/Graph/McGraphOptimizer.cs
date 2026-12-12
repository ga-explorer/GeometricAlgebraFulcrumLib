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
/// <item><b>Linear combination</b> of sums, differences, negations and integer
/// multiples, when it saves operations (see <see cref="McDagLinearCombiner"/>;
/// <see cref="MetaContextOptions.CombineLinearSubExpressions"/>).</item>
/// <item><b>Three-address reshaping</b> of n-ary sums and products into binary
/// chains, only when <see cref="MetaContextOptions.ReduceLowLevelRhsSubExpressions"/>
/// is set.</item>
/// <item><b>Lowering and scheduling.</b> A node gets a temp variable when it is used
/// more than once (in three-address mode also when it is an operation over other
/// operations); everything else is inlined into its single user. Cheap nodes (a
/// negated leaf) are never materialized. Outputs are emitted cheapest first (lowest
/// DAG height), unless <see cref="MetaContextOptions.FixOutputComputationsOrder"/> is
/// set, each preceded by the temps it needs, so temps are computed just before their
/// first use.</item>
/// <item><b>CAS refinement</b> (optional,
/// <see cref="MetaContextOptions.RefineFinalExpressionsWithCas"/>): each final RHS is
/// simplified once more and the result is kept only if it needs fewer computations.</item>
/// <item><b>Finalization.</b> Dependency data, computation order and temp naming
/// are rebuilt, without any further CAS calls.</item>
/// </list>
/// <para>
/// Every stage is timed in the <see cref="MetaContextOptimizationReport"/>. Output
/// variables keep their identity and names; intermediate variables are replaced by
/// new temps. Parameters and numbers are never changed.
/// </para>
/// </remarks>
internal sealed class McGraphOptimizer :
    MetaContextProcessorBase
{
    /// <summary>
    /// Optimize <paramref name="context"/> in place, recording each stage in <paramref name="report"/>
    /// </summary>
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
    /// Stage 1: find all computed variables the outputs depend on, in computation order
    /// </summary>
    /// <returns>The number of dead computed variables</returns>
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
    /// Stage 2: simplify the RHS of each live computed variable once using the CAS
    /// (memoized; a RHS already marked as simplified is skipped)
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

    /// <summary>
    /// The DAG node of an expression: computed variables are replaced by the node of
    /// their RHS, leaves and composites go through the builder (CSE and rewrites)
    /// </summary>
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

    /// <summary>
    /// The DAG node of a computed variable's RHS (memoized per variable)
    /// </summary>
    /// <exception cref="InvalidOperationException">If the variables form a cycle</exception>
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

    /// <summary>
    /// Stage 3: lift all live variables and set the roots (one per output variable)
    /// </summary>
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

    /// <summary>
    /// Total uses (parent references plus root references) of each reachable node
    /// </summary>
    private static Dictionary<McDagNode, int> CountTotalUses(IEnumerable<McDagNode> roots)
    {
        var (parentRefs, rootRefs) = CountUses(roots);

        foreach (var (node, count) in rootRefs)
            parentRefs[node] += count;

        return parentRefs;
    }

    /// <summary>
    /// Operations needed to compute all roots when every node is computed once
    /// </summary>
    private static int GraphCost(IEnumerable<McDagNode> roots)
    {
        var (parentRefs, _) = CountUses(roots);

        return parentRefs.Keys.Sum(n => n.LocalCost);
    }

    /// <summary>
    /// Stage 4: rewrite the roots with <see cref="McDagLinearCombiner"/>
    /// </summary>
    private string CombineLinearSubExpressions()
    {
        var combiner = new McDagLinearCombiner(_builder, CountTotalUses(_roots));

        _roots = _roots.Select(combiner.Map).ToArray();

        return $"{combiner.RewriteCount} sums rewritten, {combiner.SavedOperations} operations saved";
    }

    /// <summary>
    /// Stage 5: reshape n-ary sums and products into left-associative binary chains, so that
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

    /// <summary>
    /// The state of stage 6: reference counts, created temps, and the emitted
    /// computed variables in computation order
    /// </summary>
    private sealed class LoweringState
    {
        /// <summary>
        /// References to each node from parent nodes
        /// </summary>
        public required Dictionary<McDagNode, int> ParentRefs { get; init; }

        /// <summary>
        /// References to each node from output variables
        /// </summary>
        public required Dictionary<McDagNode, int> RootRefs { get; init; }

        /// <summary>
        /// <see cref="MetaContextOptions.ReduceLowLevelRhsSubExpressions"/>
        /// </summary>
        public required bool ThreeAddressMode { get; init; }

        /// <summary>
        /// The temp variable created for each materialized node
        /// </summary>
        public Dictionary<McDagNode, IMetaExpressionVariableComputed> Temps { get; }
            = new Dictionary<McDagNode, IMetaExpressionVariableComputed>();

        /// <summary>
        /// Temps and outputs in the order they must be computed
        /// </summary>
        public List<IMetaExpressionVariableComputed> ComputedVariables { get; }
            = new List<IMetaExpressionVariableComputed>();

        /// <summary>
        /// True if the node gets its own temp variable (see the class remarks)
        /// </summary>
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
            // user.
            return ThreeAddressMode && 
                   parentRefs >= 1 && 
                   node.Args.Any(arg => arg.IsComposite);
        }
    }

    /// <summary>
    /// Convert a node back into a meta-expression, using temps for materialized
    /// sub-expressions (created on first use)
    /// </summary>
    /// <param name="node">The node to lower</param>
    /// <param name="state">The lowering state</param>
    /// <param name="isDefinition">True when lowering the RHS of the node's own temp or output</param>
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

    /// <summary>
    /// The temp of a materialized node; on first use its definition (and the temps it
    /// needs) is emitted, so every temp is computed before it is read
    /// </summary>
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

    /// <summary>
    /// Stage 6: rebuild the context's computed variables from the DAG
    /// </summary>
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

        // Cheapest outputs first unless the user asked for a fixed order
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

    /// <summary>
    /// Stage 7: ask the CAS for a cheaper form of each final RHS (memoized)
    /// </summary>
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

    /// <summary>
    /// Stage 8: rebuild dependency data and number the temps for naming
    /// </summary>
    private void FinalizeContext()
    {
        McOptDependencyUpdate.Process(Context);

        var nameIndex = 0;
        foreach (var tempVariable in Context.GetIntermediateVariables())
            tempVariable.SetReuseInfo(false, nameIndex++);
    }

    /// <summary>
    /// Run the stages in order (see the class remarks)
    /// </summary>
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
