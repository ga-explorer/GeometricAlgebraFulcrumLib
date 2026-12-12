namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer;

/// <summary>
/// Rebuilds the dependency data (RHS atomics, depending variables, computation
/// levels and computation order) of all computed variables in a context.
/// </summary>
/// <remarks>
/// Before the optimizer rewrite this processor also ran a full CAS simplification
/// of every RHS expression each time it was called, which made every dependency
/// refresh cost one CAS round-trip per computed variable. Dependency tracking is
/// now a purely structural operation; symbolic simplification is a separate,
/// explicit step (see <see cref="MetaContext.SimplifyRhsExpressions"/>).
/// </remarks>
internal sealed class McOptDependencyUpdate :
    MetaContextProcessorBase
{
    internal static void Process(MetaContext context, bool removeNotUsedAtomics = true)
    {
        var processor = new McOptDependencyUpdate(context, removeNotUsedAtomics, false);

        processor.BeginProcessing();
    }

    /// <summary>
    /// The original behavior of this processor: simplify all RHS expressions, then
    /// rebuild dependency data. Only used by the legacy optimization pipeline.
    /// </summary>
    internal static void ProcessWithSimplification(MetaContext context, bool removeNotUsedAtomics = true)
    {
        var processor = new McOptDependencyUpdate(context, removeNotUsedAtomics, true);

        processor.BeginProcessing();
    }


    public bool RemoveNotUsedAtomics { get; }

    public bool SimplifyRhsExpressions { get; }


    private McOptDependencyUpdate(MetaContext context, bool removeNotUsedAtomics, bool simplifyRhsExpressions)
        : base(context)
    {
        RemoveNotUsedAtomics = removeNotUsedAtomics;
        SimplifyRhsExpressions = simplifyRhsExpressions;
    }


    protected override void BeginProcessing()
    {
        //Simplify RHS expressions of all computed variables
        if (SimplifyRhsExpressions)
            Context.SimplifyRhsExpressions();

        //Clear dependency data of all atomics (numbers or variables) in the context
        Context.ClearDependencyData();

        //Fill dependency lists of all variables
        foreach (var computedVar in Context.GetComputedVariables())
        {
            //Iterate over all RHS numbers and variables used in this computed variable
            foreach (var rhsAtomic in computedVar.RhsAtomicExpressions)
            {
                //Add the RHS number or variable to the cache of RHS atomics of this computed variable
                computedVar.RhsAtomicsCache.Add(rhsAtomic);

                //Add this computed variables to the list of computed variables that depend on the RHS atomic
                rhsAtomic.AddDependingVariable(computedVar);
            }

            //Update the maximum computation level for this computed variable.
            computedVar.UpdateMaxComputationLevel();
        }

        //Remove all atomics not used in computing the outputs of this context
        if (RemoveNotUsedAtomics) Context.RemoveNotUsedAtomics();

        //Update ComputationOrder property for each computed variable in the block
        var i = 0;
        foreach (var computedVariable in Context.GetComputedVariables())
            computedVariable.SetComputationOrder(i++);
    }
}
