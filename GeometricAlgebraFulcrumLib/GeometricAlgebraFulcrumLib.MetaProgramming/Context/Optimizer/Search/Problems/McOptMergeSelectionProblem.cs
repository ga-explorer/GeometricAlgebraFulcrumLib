
namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;

/// <summary>
/// Which intermediate variables of an optimized context should be dissolved (inlined
/// into the variables that read them) so that the CAS sees larger expressions and can
/// find cancellations or factorizations across them?
/// </summary>
/// <remarks>
/// <para>
/// This is the search space of the original evolutionary optimizers, made explicit:
/// bit i of a state means "dissolve intermediate variable i of the base context".
/// A state is decoded from an untouched copy of the base context, so every state is
/// reachable and every move can be undone, unlike the old mutation, which removed
/// variables from an already mutated context.
/// </para>
/// <para>
/// Decoding: copy the base context, inline the selected variables, simplify each
/// affected right hand side once with the CAS (states whose inlined expressions exceed
/// <see cref="MaxInlinedRhsComputations"/> are rejected before any CAS call, because
/// CAS time explodes with expression size), then run the context optimizer again,
/// which rebuilds the shared sub-expressions. All copies share the base context's
/// CAS cache, so repeated sub-expressions are simplified once per search.
/// </para>
/// </remarks>
public sealed class McOptMergeSelectionProblem : IMcOptSearchProblem<McOptBitVector>
{
    /// <summary>
    /// The optimized context that every state is decoded from; never modified
    /// </summary>
    public MetaContext BaseContext { get; }

    /// <summary>
    /// The cost of a decoded context
    /// </summary>
    public McOptCostFunction CostFunction { get; }

    /// <summary>
    /// Number of bits: the intermediate variables of the base context
    /// </summary>
    public int VariableCount { get; }

    /// <summary>
    /// Probability of a set bit in random states
    /// </summary>
    public double RandomStateDensity { get; init; } = 0.2;

    /// <summary>
    /// States whose inlined right hand sides exceed this size (before simplification)
    /// are infeasible and get an infinite cost without calling the CAS. CAS time grows
    /// very quickly with expression size, so this bounds the cost of one evaluation.
    /// </summary>
    public int MaxInlinedRhsComputations { get; init; } = 48;

    /// <summary>
    /// Number of states rejected by <see cref="MaxInlinedRhsComputations"/>
    /// </summary>
    public int OversizedStateCount { get; private set; }

    /// <inheritdoc />
    public string Name
        => $"Merge selection ({VariableCount} temps, {CostFunction.Name})";


    /// <param name="baseContext">
    /// An optimized context; it is never modified
    /// </param>
    /// <param name="costFunction">
    /// Defaults to <see cref="McOptCostFunction.ComputationsCount"/>
    /// </param>
    public McOptMergeSelectionProblem(MetaContext baseContext, McOptCostFunction? costFunction = null)
    {
        BaseContext = baseContext;
        CostFunction = costFunction ?? McOptCostFunction.ComputationsCount;
        VariableCount = baseContext.GetIntermediateVariables().Count();
    }


    /// <summary>
    /// All bits cleared: the base context unchanged
    /// </summary>
    public McOptBitVector CreateInitialState()
        => new McOptBitVector(VariableCount);

    /// <summary>
    /// Each bit set with probability <see cref="RandomStateDensity"/>
    /// </summary>
    public McOptBitVector CreateRandomState(Random random)
        => McOptBitVector.Random(VariableCount, RandomStateDensity, random);

    /// <summary>
    /// Strength 0 flips exactly one bit; otherwise each bit flips with probability
    /// max(strength, 1 / bit count), at least one bit
    /// </summary>
    public McOptBitVector Mutate(McOptBitVector state, Random random, double strength)
        => strength <= 0 || VariableCount == 0
            ? state.Mutate(random, 0)
            : state.Mutate(random, Math.Max(strength, 1d / VariableCount));

    /// <summary>
    /// Uniform crossover
    /// </summary>
    public McOptBitVector Crossover(McOptBitVector parent1, McOptBitVector parent2, Random random)
        => McOptBitVector.UniformCrossover(parent1, parent2, random);

    /// <summary>
    /// The bit text
    /// </summary>
    public string GetStateKey(McOptBitVector state)
        => state.Key;

    /// <summary>
    /// The cost of the decoded context, or infinity for an oversized state
    /// </summary>
    public double Evaluate(McOptBitVector state)
    {
        var context = TryDecode(state);

        if (context is null)
        {
            OversizedStateCount++;
            return double.PositiveInfinity;
        }

        return CostFunction.ComputeCost(context);
    }

    /// <summary>
    /// Build the context that a state represents. The base context is not modified.
    /// </summary>
    public MetaContext Decode(McOptBitVector state)
    {
        return TryDecode(state) ??
               throw new InvalidOperationException($"State {state} exceeds {nameof(MaxInlinedRhsComputations)}");
    }

    /// <summary>
    /// Like <see cref="Decode"/>, but returns null for an oversized state
    /// </summary>
    public MetaContext? TryDecode(McOptBitVector state)
    {
        if (state.Length != VariableCount)
            throw new ArgumentException("State length does not match the base context", nameof(state));

        var context = BaseContext.GetContextCopy();

        if (state.OnesCount == 0)
            return context;

        if (!context.TryRemoveIntermediateVariables(new SortedSet<int>(state.OnesIndices), MaxInlinedRhsComputations))
            return null;

        context.OptimizeContext();

        return context;
    }
}
